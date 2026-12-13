using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace MagicalGirl2D
{
    public struct FingerAnchorPoint
    {
        public string Key;
        public Vector2 UnityLocal;
        public float Depth;
        public bool IsInFrontOfBody;
    }

    public class SpriteFrameAnchors
    {
        public string SpriteName;
        public int FrameIndex;
        public bool WireEnabled;
        public string WirePhase; // "none" | "charge" | "active" | "pull" | "release"
        public string DefaultLeftKey = "left_index";
        public string DefaultRightKey = "right_index";
        public readonly Dictionary<string, FingerAnchorPoint> Fingers = new Dictionary<string, FingerAnchorPoint>(10);

        public bool TryGetFinger(string key, out FingerAnchorPoint point)
        {
            return Fingers.TryGetValue(key, out point);
        }

        public bool TryGetDefaultLeft(out FingerAnchorPoint point)
        {
            return Fingers.TryGetValue(DefaultLeftKey, out point);
        }

        public bool TryGetDefaultRight(out FingerAnchorPoint point)
        {
            return Fingers.TryGetValue(DefaultRightKey, out point);
        }
    }

    /// <summary>
    /// Zero-dependency runtime database for Assets/MagicalGirl2D/Data/fingertip_anchors.json.
    /// Provides O(1) lookup by Sprite.name and converts 10 fingertip anchors into world space
    /// with automatic SpriteRenderer.flipX mirroring and front/back depth sorting!
    /// </summary>
    public class FingertipAnchorDatabase : MonoBehaviour
    {
        public static readonly string[] All10FingerKeys =
        {
            "left_thumb", "left_index", "left_middle", "left_ring", "left_pinky",
            "right_thumb", "right_index", "right_middle", "right_ring", "right_pinky"
        };

        [Header("Anchor Data Asset (Auto-Wired by Setup Tool)")]
        public TextAsset anchorsJsonAsset;

        private readonly Dictionary<string, SpriteFrameAnchors> _bySpriteName =
            new Dictionary<string, SpriteFrameAnchors>(StringComparer.Ordinal);

        public int LoadedFrameCount => _bySpriteName.Count;

        private void Awake()
        {
            LoadDatabase();
        }

        public void LoadDatabase()
        {
            _bySpriteName.Clear();
            if (anchorsJsonAsset == null || string.IsNullOrEmpty(anchorsJsonAsset.text))
            {
                Debug.LogWarning("[MagicalGirl2D] FingertipAnchorDatabase has no anchorsJsonAsset assigned.");
                return;
            }

            try
            {
                var root = MiniJson.Parse(anchorsJsonAsset.text) as Dictionary<string, object>;
                if (root == null || !root.TryGetValue("characters", out var charsObj)) return;
                var charsDict = charsObj as Dictionary<string, object>;
                if (charsDict == null) return;

                foreach (var charKv in charsDict)
                {
                    var animsDict = charKv.Value as Dictionary<string, object>;
                    if (animsDict == null) continue;

                    foreach (var animKv in animsDict)
                    {
                        var animData = animKv.Value as Dictionary<string, object>;
                        if (animData == null || !animData.TryGetValue("directions", out var dirsObj)) continue;
                        var dirsDict = dirsObj as Dictionary<string, object>;
                        if (dirsDict == null) continue;

                        foreach (var dirKv in dirsDict)
                        {
                            var framesList = dirKv.Value as List<object>;
                            if (framesList == null) continue;

                            foreach (var fObj in framesList)
                            {
                                var fDict = fObj as Dictionary<string, object>;
                                if (fDict == null) continue;

                                var record = ParseFrame(fDict);
                                if (record != null && !string.IsNullOrEmpty(record.SpriteName))
                                {
                                    _bySpriteName[record.SpriteName] = record;
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[MagicalGirl2D] Failed to parse fingertip_anchors.json: {ex.Message}");
            }
        }

        public bool TryGetFrame(string spriteName, out SpriteFrameAnchors anchors)
        {
            if (_bySpriteName.Count == 0 && anchorsJsonAsset != null) LoadDatabase();
            if (string.IsNullOrEmpty(spriteName))
            {
                anchors = null;
                return false;
            }
            return _bySpriteName.TryGetValue(spriteName, out anchors);
        }

        /// <summary>
        /// Converts a FingerAnchorPoint into exact world space, automatically mirroring X when flipX == true.
        /// </summary>
        public static Vector3 ToWorldPosition(Transform ownerTransform, SpriteRenderer sr, in FingerAnchorPoint pt, float zOffset = 0f)
        {
            float lx = (sr != null && sr.flipX) ? -pt.UnityLocal.x : pt.UnityLocal.x;
            float ly = pt.UnityLocal.y;
            return ownerTransform.TransformPoint(new Vector3(lx, ly, zOffset));
        }

        private static SpriteFrameAnchors ParseFrame(Dictionary<string, object> fDict)
        {
            var rec = new SpriteFrameAnchors
            {
                SpriteName = GetString(fDict, "sprite_name", ""),
                FrameIndex = GetInt(fDict, "frame", 0),
                WireEnabled = GetBool(fDict, "wire_enabled", false),
                WirePhase = GetString(fDict, "wire_phase", "none")
            };

            if (fDict.TryGetValue("anchors", out var ancObj) && ancObj is Dictionary<string, object> ancDict)
            {
                rec.DefaultLeftKey = GetString(ancDict, "default_left", "left_index");
                rec.DefaultRightKey = GetString(ancDict, "default_right", "right_index");

                if (ancDict.TryGetValue("fingers", out var finObj) && finObj is Dictionary<string, object> finDict)
                {
                    foreach (var kv in finDict)
                    {
                        if (kv.Value is Dictionary<string, object> ptDict)
                        {
                            Vector2 local = Vector2.zero;
                            if (ptDict.TryGetValue("unity_local", out var ulObj) && ulObj is List<object> ulList && ulList.Count >= 2)
                            {
                                local.x = Convert.ToSingle(ulList[0], CultureInfo.InvariantCulture);
                                local.y = Convert.ToSingle(ulList[1], CultureInfo.InvariantCulture);
                            }

                            rec.Fingers[kv.Key] = new FingerAnchorPoint
                            {
                                Key = kv.Key,
                                UnityLocal = local,
                                Depth = GetFloat(ptDict, "depth", 4f),
                                IsInFrontOfBody = GetBool(ptDict, "is_in_front_of_body", true)
                            };
                        }
                    }
                }
            }
            return rec;
        }

        private static string GetString(Dictionary<string, object> d, string k, string def) =>
            d.TryGetValue(k, out var v) && v != null ? v.ToString() : def;

        private static int GetInt(Dictionary<string, object> d, string k, int def) =>
            d.TryGetValue(k, out var v) && v != null ? Convert.ToInt32(v, CultureInfo.InvariantCulture) : def;

        private static float GetFloat(Dictionary<string, object> d, string k, float def) =>
            d.TryGetValue(k, out var v) && v != null ? Convert.ToSingle(v, CultureInfo.InvariantCulture) : def;

        private static bool GetBool(Dictionary<string, object> d, string k, bool def) =>
            d.TryGetValue(k, out var v) && v != null ? Convert.ToBoolean(v, CultureInfo.InvariantCulture) : def;

        // ----------------------------------------------------------------------
        // Lightweight Zero-Dependency JSON Parser (Editor & Runtime Build Safe)
        // ----------------------------------------------------------------------
        private sealed class MiniJson
        {
            private readonly string _src;
            private int _pos;

            private MiniJson(string src) { _src = src; _pos = 0; }

            public static object Parse(string json) => new MiniJson(json).ParseValue();

            private void SkipWs()
            {
                while (_pos < _src.Length && char.IsWhiteSpace(_src[_pos])) _pos++;
            }

            private object ParseValue()
            {
                SkipWs();
                if (_pos >= _src.Length) return null;
                char c = _src[_pos];
                if (c == '{') return ParseObject();
                if (c == '[') return ParseArray();
                if (c == '"') return ParseString();
                if (c == 't') { _pos += 4; return true; }
                if (c == 'f') { _pos += 5; return false; }
                if (c == 'n') { _pos += 4; return null; }
                return ParseNumber();
            }

            private Dictionary<string, object> ParseObject()
            {
                var dict = new Dictionary<string, object>();
                _pos++; // '{'
                while (true)
                {
                    SkipWs();
                    if (_pos >= _src.Length || _src[_pos] == '}') { _pos++; break; }
                    string key = ParseString();
                    SkipWs();
                    if (_pos < _src.Length && _src[_pos] == ':') _pos++;
                    dict[key] = ParseValue();
                    SkipWs();
                    if (_pos < _src.Length && _src[_pos] == ',') { _pos++; continue; }
                    if (_pos < _src.Length && _src[_pos] == '}') { _pos++; break; }
                }
                return dict;
            }

            private List<object> ParseArray()
            {
                var list = new List<object>();
                _pos++; // '['
                while (true)
                {
                    SkipWs();
                    if (_pos >= _src.Length || _src[_pos] == ']') { _pos++; break; }
                    list.Add(ParseValue());
                    SkipWs();
                    if (_pos < _src.Length && _src[_pos] == ',') { _pos++; continue; }
                    if (_pos < _src.Length && _src[_pos] == ']') { _pos++; break; }
                }
                return list;
            }

            private string ParseString()
            {
                _pos++; // '"'
                var sb = new StringBuilder();
                while (_pos < _src.Length)
                {
                    char c = _src[_pos++];
                    if (c == '"') break;
                    if (c == '\\' && _pos < _src.Length)
                    {
                        char e = _src[_pos++];
                        sb.Append(e switch
                        {
                            'n' => '\n',
                            'r' => '\r',
                            't' => '\t',
                            '"' => '"',
                            '\\' => '\\',
                            _ => e
                        });
                    }
                    else
                    {
                        sb.Append(c);
                    }
                }
                return sb.ToString();
            }

            private double ParseNumber()
            {
                int start = _pos;
                while (_pos < _src.Length && "0123456789+-.eE".IndexOf(_src[_pos]) >= 0) _pos++;
                string sub = _src.Substring(start, _pos - start);
                return double.Parse(sub, CultureInfo.InvariantCulture);
            }
        }
    }
}
