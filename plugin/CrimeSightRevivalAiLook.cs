// CRIMESIGHT Revival - the outside AI player's own look (server/aiplayer.py).
//
// In a match where an outside AI plays Sherlock or Moriarty, that role is a robot dressed like them in the game's scenes
// (KillCutPrefab, the murder; p0155_Demo_scene, the murder stopped; p0220_Demo_scene, the detection), where c_hum_10 is
// Sherlock and c_hum_11 Moriarty, and in the lines other players see: after a murder or an arrest
// (CharaTalkSignalReceiver) and after a right final accusation (DetectiveManager.DialogueArrestSuccess). The rest of
// their lines are only for the player in that role. It is also in the pictures of the two splash screens (Hud: Moriarty's
// assail, Sherlock's villain reveal) and the winner's on the Results screen, when its role wins. The server says which role
// with "CsrAiLook" (Team.cs) when the match starts; the log doesn't name it, as the match is still secret then. The
// detection plays at the end of a day, so from the first one on everybody knows it when the AI is Sherlock (decided: the
// robot shows in every scene). Leaving the match undoes it all.
//
// The models (ai_look/*.glb.gz) are built on the game's own skeletons, so they go on by the bones' names and move like the
// originals, coat included. Their faces have the shapes of the game's faces (eyes, eyebrows, mouth) under the same
// names, copied from the hidden original every frame: they blink and talk when it does.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using HarmonyLib;
using UnityEngine;

namespace CrimeSightRevival.Mods
{
    static class AiLook
    {
        internal const string SceneKey = "scene";          // Models: a scene's character, still in its rest pose
        const string Prefix = "@ai_";                      // Models: the id of a model that comes in this DLL

        const float Raise = 0.05f, Back = 0.08f;           // the detection's close-up: the robot's face is higher and wider

        // Sherlock's middle finger tip, on its last bone; the original's glasses and the way from them to the robot's, on the head
        static readonly Vector3 FingerTip = new(0.024f, 0.0027f, -0.0002f), Glasses = new(-0.003f, 0.0365f, 0.0883f), ToGlasses = new(0.003f, 0.0658f, 0.0314f);

        static string _role;
        static string _last;                               // the role of the match that just ended, for its results
        static bool _inMatch;
        static Task<Glb.Model> _reading;
        static Sprite _picture, _win, _winSide;
        static readonly List<(UnityEngine.UI.Image on, Sprite s)> _splash = new();
        static (HintTalkData d, Sprite orig) _talk;
        static (Transform all, Transform cam) _zoom;       // the detection's cameras, and the one that films it
        static (Transform head, Transform upper, Transform fore, Transform hand, Transform left, Transform[] index, Transform[] middle) _arm;   // the murder stopped: his right arm

        internal static void Init(Harmony h)
        {
            const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
            h.Patch(AccessTools.DeclaredMethod(typeof(CharaTalkDialogue), "OpenTalkDialogue"), prefix: new HarmonyMethod(typeof(AiLook).GetMethod(nameof(BeforeTalk), F)));
            h.Patch(AccessTools.DeclaredMethod(typeof(UTJ.SpringManager), "Awake"), postfix: new HarmonyMethod(typeof(AiLook).GetMethod(nameof(AfterAwake), F)));
            h.Patch(AccessTools.DeclaredMethod(typeof(ResultHud), "Awake"), prefix: new HarmonyMethod(typeof(AiLook).GetMethod(nameof(BeforeResults), F)));
            foreach (var open in new[] { "OpenCutSceneSherlock", "OpenCutSceneMoriarty" })
                h.Patch(AccessTools.DeclaredMethod(typeof(Hud), open), prefix: new HarmonyMethod(typeof(AiLook).GetMethod(nameof(BeforeSplash), F)));
        }

        internal static bool IsModel(string id) => id.StartsWith(Prefix);

        /// <summary>The server's message: the role the outside AI plays.</summary>
        internal static void Set(string role)
        {
            if (role != "sherlock" && role != "moriarty") { Clear(); return; }
            if (role == _role) return;
            Clear();
            _role = role;
            _reading = Task.Run(() => Read(role));      // ready long before a scene needs it
            Plugin.L.LogInfo("[AI look] ready");
        }

        /// <summary>From the match to its results: everything as it was. By the game's own scene name, as Rematch goes from
        /// the results straight to the next match, with the same GameManager. The final accusation is still the match.</summary>
        internal static void Frame()
        {
            if (_role == null && _last == null) return;
            bool match = SceneSequenceManager.IsInGame() || SceneSequenceManager.GetActiveSceneId() == "Final Reasoning";
            if (match) _last = null;
            if (_role == null) return;
            Zoom();
            if (_inMatch && !match)
            {
                string role = _role;
                Clear();
                _last = role;
                return;
            }
            _inMatch = match;
        }

        static void Clear()
        {
            _last = null;
            if (_role == null) return;
            UndoTalk();
            UndoSplash();
            Models.DropScene(Prefix + _role);
            _role = null;
            _reading = null;
            _inMatch = false;
            _zoom = default;
            _arm = default;
            Plugin.L.LogInfo("[AI look] off");
        }

        // ------------------------------------------------------------ dialogues
        static void UndoTalk()
        {
            if (_talk.d != null) _talk.d.CharaImage = _talk.orig;
            _talk = default;
            DestroyPicture(_picture);
            _picture = null;
        }

        static void DestroyPicture(Sprite s)
        {
            if (s == null) return;
            UnityEngine.Object.Destroy(s.texture);
            UnityEngine.Object.Destroy(s);
        }

        static void BeforeTalk(ref HintTalkData __0)
        {
            try
            {
                if (_role == null || __0 == null || !Regex.IsMatch(__0.dataName ?? "", "^ctg_talk_" + _role + "_(.*OpponentsSide|fDArrestSuccess)$")) return;
                var orig = __0.CharaImage;
                if (orig == null || orig == _picture) return;
                UndoTalk();
                orig.hideFlags |= HideFlags.DontUnloadUnusedAsset;          // nothing else may hold them meanwhile
                orig.texture.hideFlags |= HideFlags.DontUnloadUnusedAsset;
                _picture = Picture(orig.name.Substring("talk_chara_".Length), orig);
                _talk = (__0, orig);
                __0.CharaImage = _picture;
                Plugin.L.LogInfo("[AI look] " + __0.dataName);
            }
            catch (Exception e) { Plugin.L.LogWarning("[AI look] dialogue: " + e.Message); }
        }

        /// <summary>The robot's picture, at the size and place of the game's.</summary>
        static Sprite Picture(string name, Sprite orig)
        {
            var r = orig.rect;
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = "csr_ai_talk", hideFlags = HideFlags.DontUnloadUnusedAsset };
            ImageConversion.LoadImage(t, Resource(name + ".png"), false);
            t.wrapMode = TextureWrapMode.Clamp;
            var s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(orig.pivot.x / r.width, orig.pivot.y / r.height), orig.pixelsPerUnit * t.width / r.width);
            s.name = "csr_ai_talk";
            s.hideFlags = HideFlags.DontUnloadUnusedAsset;
            return s;
        }

        // ------------------------------------------------------------ splash screens
        /// <summary>The robot's role in its splash screen: the eyes, the blur and the whole picture. The animation only moves
        /// and fades them.</summary>
        static void BeforeSplash(Hud __instance)
        {
            try
            {
                if (_role == null || _splash.Count > 0) return;
                var all = _role == "sherlock" ? __instance.CutSceneSherlockObj : __instance.CutSceneMoriartyObj;
                foreach (var i in all.GetComponentsInChildren<UnityEngine.UI.Image>(true))
                {
                    string part = i.name switch { "chara_horiz" => "eyes", "chara_blur" => "blur", "chara_End" => "end", _ => null };
                    if (part == null) continue;
                    var s = Picture(_role + "_cut_" + part, i.sprite);
                    i.overrideSprite = s;
                    _splash.Add((i, s));
                }
                Plugin.L.LogInfo($"[AI look] splash: {_splash.Count} pictures");
            }
            catch (Exception e) { Plugin.L.LogWarning("[AI look] splash: " + e.Message); }
        }

        static void UndoSplash()
        {
            foreach (var (on, s) in _splash)
            {
                if (on != null) on.overrideSprite = null;
                DestroyPicture(s);
            }
            _splash.Clear();
        }

        // ------------------------------------------------------------ results
        /// <summary>The Results screen shows the winner: full screen first, then beside the newspaper. If it is the robot's role,
        /// it is the robot.</summary>
        static void BeforeResults(ResultHud __instance)
        {
            try
            {
                string role = _role ?? _last;
                if (role == null) return;
                DestroyPicture(_win);
                DestroyPicture(_winSide);
                if (role == "sherlock")
                {
                    __instance.SherlockSpriteMain = _win = Picture("sherlock_win", __instance.SherlockSpriteMain);
                    __instance.SherlockSpriteSub = _winSide = Picture("sherlock_win_side", __instance.SherlockSpriteSub);
                }
                else
                {
                    __instance.MoriartySpriteMain = _win = Picture("moriarty_win", __instance.MoriartySpriteMain);
                    __instance.MoriartySpriteSub = _winSide = Picture("moriarty_win_side", __instance.MoriartySpriteSub);
                }
                Plugin.L.LogInfo("[AI look] results");
            }
            catch (Exception e) { Plugin.L.LogWarning("[AI look] results: " + e.Message); }
        }

        // ------------------------------------------------------------ scenes
        /// <summary>A character of a scene is being created: its cloth script is on the model itself.</summary>
        static void AfterAwake(UTJ.SpringManager __instance)
        {
            try
            {
                if (_role == null || !__instance.name.StartsWith(_role == "sherlock" ? "c_hum_10" : "c_hum_11")) return;
                Transform scene = null;
                for (var t = __instance.transform.parent; t != null; t = t.parent)
                    if (t.name.StartsWith("KillCutPrefab") || t.name.Contains("_Demo_scene")) scene = t;
                if (scene == null) return;
                if (scene.name.StartsWith("p0220")) _zoom = (scene.Find("VituralCameras"), scene.Find("VituralCameras/cam_offset_2/CM vcam_p0220_2"));
                if (scene.name.StartsWith("p0155") && _role == "sherlock")
                {
                    var b = new Dictionary<string, Transform>();
                    foreach (var t in __instance.GetComponentsInChildren<Transform>(true)) b[t.name] = t;
                    _arm = (b["SKL_004_HEAD"], b["SKL_021_RUARM"], b["SKL_022_RFARM"], b["SKL_023_RHAND"], b["SKL_013_LHAND"],
                            new[] { b["SKL_204_RF21"], b["SKL_205_RF22"], b["SKL_206_RF23"] }, new[] { b["SKL_207_RF31"], b["SKL_208_RF32"], b["SKL_209_RF33"] });
                }
                Models.DressScene(__instance.gameObject, Prefix + _role);
            }
            catch (Exception e) { Plugin.L.LogWarning("[AI look] scene: " + e); }
        }

        /// <summary>The detection's close-up is aimed at the original's face, and the robot's is higher and wider: the cameras rise
        /// and step back as this one zooms in, by its own movement (z from 1.05, his hands together, to 0.5, the close-up, and back).</summary>
        static void Zoom()
        {
            if (_zoom.all == null || _zoom.cam == null) return;
            _zoom.all.localPosition = new Vector3(0, Raise, Back) * Mathf.Clamp01((1.05f - _zoom.cam.localPosition.z) / 0.55f);
        }

        /// <summary>Sherlock pushes up his glasses with his middle finger, and the robot's are higher and further out: as it comes
        /// near the original's, the arm takes it the rest of the way. The index, raised in front of them, bends like the middle
        /// one, under the brim of the hat. Not with his hands together in front of his face. After the animations, which set
        /// the arm anew every frame.</summary>
        internal static void Reach()
        {
            var (head, upper, fore, hand, left, index, middle) = _arm;
            if (head == null) return;
            float off = Vector3.Distance(head.InverseTransformPoint(middle[2].TransformPoint(FingerTip)), Glasses);
            float w = (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.06f, 0.25f, off)))
                    * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.15f, 0.35f, Vector3.Distance(hand.position, left.position)));
            if (w <= 0) return;
            Vector3 s = upper.position, e = fore.position, h = hand.position, to = h + head.TransformVector(ToGlasses) * w;
            var turned = hand.rotation;
            float a = Vector3.Distance(s, e), b = Vector3.Distance(e, h), c = Mathf.Min(Vector3.Distance(s, to), a + b - 0.001f);
            var u = (to - s).normalized;
            float x = (a * a + c * c - b * b) / (2 * c);                    // the elbow, bent the way it was
            var elbow = s + u * x + Vector3.ProjectOnPlane(e - s, u).normalized * Mathf.Sqrt(Mathf.Max(0, a * a - x * x));
            upper.rotation = Quaternion.FromToRotation(e - s, elbow - s) * upper.rotation;
            fore.rotation = Quaternion.FromToRotation(hand.position - fore.position, to - fore.position) * fore.rotation;
            hand.rotation = turned;
            for (int i = 0; i < 3; i++) index[i].localRotation = Quaternion.Slerp(index[i].localRotation, middle[i].localRotation, w);
        }

        internal static Glb.Model ReadModel(string id) => _reading != null ? _reading.GetAwaiter().GetResult() : Read(id.Substring(Prefix.Length));

        static Glb.Model Read(string role)
        {
            using var z = new GZipStream(new MemoryStream(Resource(role + ".glb.gz")), CompressionMode.Decompress);
            var ms = new MemoryStream();
            z.CopyTo(ms);
            var model = Glb.Read(ms.ToArray(), shapes: true);
            Parallel.ForEach(model.images, i => TexDec.Prepare(i));
            return model;
        }

        static byte[] Resource(string name)
        {
            using var st = typeof(AiLook).Assembly.GetManifestResourceStream("CrimeSightRevival.AiLook." + name);
            var ms = new MemoryStream();
            st.CopyTo(ms);
            return ms.ToArray();
        }
    }

    static partial class Models
    {
        static readonly Regex FaceShape = new(@"^(eye|eyeblow|mouth)\..*_\d\d_([a-z]+)$");      // eye.face_target_eye_01_closedown

        /// <summary>Puts a model of ours on a scene's character, with its face following the original's.</summary>
        internal static void DressScene(GameObject root, string id)
        {
            var a = ApplyCustom(root, CustomPrefix + id, AiLook.SceneKey);
            if (a == null) return;
            foreach (var an in root.GetComponentsInChildren<Animator>(true)) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;   // hidden, but it still leads
            a.faces = new List<(SkinnedMeshRenderer, int, SkinnedMeshRenderer, int)>();
            foreach (var r in a.shown)
            {
                var to = r.TryCast<SkinnedMeshRenderer>();
                to.rootBone = a.saved[0].rootBone;               // the shader fades it in from there
                var shade = new Color[to.sharedMesh.vertexCount];
                Array.Fill(shade, new Color(0.79f, 0.79f, 0.79f, 0.71f));    // the usual one in the game's meshes: how it dissolves goes by it
                to.sharedMesh.colors = shade;
                foreach (var s in a.saved)
                    for (int i = 0; s.mesh != null && i < s.mesh.blendShapeCount; i++)
                    {
                        var m = FaceShape.Match(s.mesh.GetBlendShapeName(i));
                        int j = m.Success ? to.sharedMesh.GetBlendShapeIndex(m.Groups[1].Value + "_" + m.Groups[2].Value) : -1;
                        if (j >= 0) a.faces.Add((s.smr, i, to, j));
                    }
            }
            _applied[root.GetInstanceID()] = a;
            Plugin.L.LogInfo($"[AI look] {root.name}: {a.faces.Count} face shapes follow the original's");
        }

        /// <summary>The material of the character's clothes (the hair and the skin have other shading).</summary>
        static Material Clothes(SkinnedMeshRenderer body)
        {
            foreach (var m in body.sharedMaterials) if (m != null && m.name.Contains("_clot")) return m;
            return body.sharedMaterial;
        }

        internal static void DropScene(string id)
        {
            foreach (var k in new List<int>(_applied.Keys))
                if (_applied[k].target == CustomPrefix + id) { Revert(_applied[k]); _applied.Remove(k); }
            Unload(id);
        }

        static MaterialPropertyBlock _block;

        /// <summary>The scene's changes to the hidden original, on the model: its face shapes and its material's values
        /// (the light's direction, fading out).</summary>
        static void LateFaces()
        {
            AiLook.Reach();
            _block ??= new MaterialPropertyBlock();
            foreach (var a in _applied.Values)
            {
                if (a.faces == null || a.root == null) continue;
                foreach (var (from, i, to, j) in a.faces) if (from != null && to != null) to.SetBlendShapeWeight(j, from.GetBlendShapeWeight(i));
                var body = a.saved[0].smr;
                if (body == null) continue;
                var look = Clothes(body);
                body.GetPropertyBlock(_block);                                  // what the scene animates (the light, dissolving)
                foreach (var r in a.shown)
                {
                    if (r == null || look == null) continue;
                    var m = r.sharedMaterial;
                    var tex = m.GetTexture("_Tex2D_Color");
                    m.CopyPropertiesFromMaterial(look);
                    Textures(m, tex);
                    r.SetPropertyBlock(_block);
                }
            }
        }
    }
}
