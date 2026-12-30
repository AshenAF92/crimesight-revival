// CRIMESIGHT Revival - the ending's scene in replays.
//
// A replay only shows the board turn by turn. On the last one, where the arrow to the next turn would disappear, a button
// with a knife takes its place. It plays the scene the match ended with, with its villain, target and weapon, where they
// were: the game's murder scene, or the one where Sherlock stops it (p0155_Demo_scene: the villain was found out and their
// last turn went by without a murder). Then it comes back to the last turn. A match that ended with an accusation or a
// forfeit had no scene: no button.
//
// The villain and the target are in every replay (PAWN_SET_KILLER_TARGET). The weapon is the one the villain carried in
// the last recorded turn; one picked up in the very turn of the murder isn't recorded, so the match's own murder scene
// notes it and the replay file keeps it ("weapon").

using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.Json;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using DataType = ReplayData.DataType;

namespace CrimeSightRevival.Mods
{
    static partial class Replays
    {
        static int _murderWeapon = -1;      // the weapon (item id) of the last match's murder, or of the replay from the list
        static bool _hadScene;              // that match ended with a scene (not with an accusation or a forfeit)
        static bool _scene;                 // the ending's scene is playing in a replay
        static Button _sceneButton;
        static UnityEngine.Events.UnityAction _onScene;

        // ------------------------------------------------------------ what happened
        /// <summary>A real match's murder: its weapon, for the replay.</summary>
        static void BeforeKillScene(GameManager __instance)
        {
            if (ReplayManager.IsReplay()) return;
            _hadScene = true;
            try { _murderWeapon = __instance.killerPawn?.weaponItem != null ? __instance.killerPawn.weaponItemId : -1; }
            catch (Exception e) { _murderWeapon = -1; Plugin.L.LogWarning("[Replays] the murder's weapon: " + e.Message); }
        }

        /// <summary>A real match's scene where Sherlock stops the murder.</summary>
        static void BeforeStoppedScene() { if (!ReplayManager.IsReplay()) _hadScene = true; }

        static bool EndedInMurder(ResultInfo r) => r != null && r.stateType == ResultInfo.StateType.KILL_SUCCESS;

        /// <summary>A saved replay's ending, for the game (its last turn says whether the target died) and the button.</summary>
        static void ReadEnding(JsonElement r, ReplayManager rm)
        {
            bool murder;
            if (r.TryGetProperty("murder", out var m)) murder = m.GetBoolean();
            else
            {
                // saved before that was noted: Moriarty's side won, with the villain and the target in the same place
                string result = r.TryGetProperty("result", out var res) ? res.GetString() : "";
                murder = result == (rm.isMoriarty || rm.isIrene ? "win" : "lose") && Together(rm);
            }
            NoteEnding(r, murder);
            rm.savedResultInfo = new ResultInfo
            {
                stateType = murder ? ResultInfo.StateType.KILL_SUCCESS : ResultInfo.StateType.ARREST_SUCCESS
            };
        }

        static void NoteEnding(JsonElement r, bool murder)
        {
            _murderWeapon = r.TryGetProperty("weapon", out var w) ? w.GetInt32() : -1;
            // (1.6.10 only noted a forfeit, and before that nothing: only a murder is certain)
            _hadScene = r.TryGetProperty("scene", out var s) ? s.GetBoolean() : murder && !(r.TryGetProperty("forfeit", out var f) && f.GetBoolean());
        }

        static (string killer, string target) Roles(ReplayManager rm)
        {
            string k = null, t = null;
            foreach (var d in rm.registReplayData)
            {
                if (d.dataType != DataType.PAWN_SET_KILLER_TARGET) continue;
                if (d.isKiller) k = d.nameId;
                if (d.isTarget) t = d.nameId;
            }
            return (k, t);
        }

        static bool Together(ReplayManager rm)
        {
            var (killer, target) = Roles(rm);
            HashSet<int> k = new(), t = new();
            foreach (var d in rm.registReplayData)
                if (d.dataType == DataType.PAWN && d.turn == rm.replayMaxTurn)
                {
                    if (d.nameId == killer) k.Add(d.gridId);
                    if (d.nameId == target) t.Add(d.gridId);
                }
            return k.Overlaps(t);
        }

        /// <summary>The item id of the villain's weapon (the murder's, or the last one they carried), or -1.</summary>
        static int Weapon(ReplayManager rm, string killer)
        {
            if (_murderWeapon >= 0) return _murderWeapon;
            int turn = -1, id = -1;
            foreach (var d in rm.registReplayData)
                if (d.dataType == DataType.PAWN_INVENTORY_WEAPON && d.nameId == killer && d.turn >= turn) { turn = d.turn; id = d.uniqId; }
            return id;
        }

        // ------------------------------------------------------------ the button
        static IntPtr _askedPanel;
        static bool _hasScene;
        static float _sceneSince;           // when it took the arrow's place

        /// <summary>The scene's button, where the last turn's right arrow would be.</summary>
        internal static Button SceneButton => _sceneButton;

        static void SceneFrame()
        {
            if (!ReplayManager.IsReplay()) { _askedPanel = IntPtr.Zero; return; }
            var rm = ReplayManager.Instance;
            var panel = rm != null ? rm.replayPlayPanel : null;
            if (panel == null || panel.RightButton == null || GameManager.instance == null || GameManager.instance.pawns == null) return;
            if (_askedPanel != panel.Pointer)
            {
                _askedPanel = panel.Pointer;
                _hasScene = _hadScene && (!EndedInMurder(rm.savedResultInfo) || Weapon(rm, Roles(rm).killer) >= 0);
                if (_sceneButton != null) UnityEngine.Object.Destroy(_sceneButton.gameObject);
                _sceneButton = null;
            }
            if (!_hasScene) return;
            if (_sceneButton == null) MakeSceneButton(panel);
            bool show = rm.GetReplayTurn() >= rm.GetReplayMaxTurn() && !panel.RightButton.gameObject.activeSelf;
            if (_sceneButton.gameObject.activeSelf == show) return;
            _sceneButton.gameObject.SetActive(show);
            _sceneSince = Time.unscaledTime;
        }

        static void MakeSceneButton(ReplayPlayPanel panel)
        {
            var src = panel.RightButton;
            var go = UnityEngine.Object.Instantiate(src.gameObject, src.transform.parent);
            go.name = "CsrSceneButton";
            go.SetActive(false);
            _sceneButton = go.GetComponent<Button>();
            _sceneButton.onClick = new Button.ButtonClickedEvent();
            _onScene ??= DelegateSupport.ConvertDelegate<UnityEngine.Events.UnityAction>(new Action(PlayScene));
            _sceneButton.onClick.AddListener(_onScene);
            try { UIScriptingHelper.SetMouseOverSoundEvent(_sceneButton); } catch { }     // the copy loses the game's
            if (_knife == null) _knife = Knife(src.image.sprite, GameSprite("icon_poss_arm"));
            if (_knife != null) _sceneButton.image.sprite = _knife;
        }

        static Sprite _knife;

        /// <summary>The arrow's button with a knife in the arrow's place: the one of the game's "has a weapon" mark (white on
        /// a red diamond), in the arrow's black.</summary>
        static Sprite Knife(Sprite arrow, Sprite mark)
        {
            if (arrow == null || mark == null) return null;
            Texture2D a = Roster.SpriteToTex(arrow), m = Roster.SpriteToTex(mark);
            Color32[] ap = Px.Get(a), mp = Px.Get(m);
            int aw = a.width, ah = a.height, mw = m.width, mh = m.height;
            UnityEngine.Object.Destroy(a);
            UnityEngine.Object.Destroy(m);
            // the arrow out: each of its rows takes the button's own colours, from one side of it to the other
            int left = aw * 32 / 101, right = aw * 67 / 101;
            for (int y = ah * 17 / 64; y < ah * 51 / 64; y++)
            {
                Color32 l = ap[y * aw + left], r = ap[y * aw + right];
                for (int x = left + 1; x < right; x++)
                {
                    int t = x - left, n = right - left;
                    byte Mix(byte p, byte q) => (byte)((p * (n - t) + q * t) / n);
                    ap[y * aw + x] = Px.C(Mix(l.r, r.r), Mix(l.g, r.g), Mix(l.b, r.b), Mix(l.a, r.a));
                }
            }
            // the knife in, on the arrow's middle: only the mark's white is not red
            int ox = aw * 50 / 101 - mw / 2, oy = ah * 34 / 64 - mh / 2;
            for (int y = 0; y < mh; y++)
                for (int x = 0; x < mw; x++)
                {
                    int ax = x + ox, ay = y + oy;
                    var c = mp[y * mw + x];
                    if (c.a < 255 || ax < 0 || ay < 0 || ax >= aw || ay >= ah) continue;
                    float k = 1f - FM.Clamp01((Math.Min(c.g, c.b) - 90) / 165f);
                    var b = ap[ay * aw + ax];
                    ap[ay * aw + ax] = Px.C((byte)(b.r * k), (byte)(b.g * k), (byte)(b.b * k), (byte)(255 - (255 - b.a) * k));
                }
            // with the arrow's empty edges, which its picture leaves out
            int w = (int)arrow.rect.width, h = (int)arrow.rect.height;
            int px = (int)arrow.textureRectOffset.x, py = (int)arrow.textureRectOffset.y;
            var whole = new Color32[w * h];
            for (int y = 0; y < ah && y + py < h; y++)
                for (int x = 0; x < aw && x + px < w; x++) whole[(y + py) * w + x + px] = ap[y * aw + x];
            var sp = Sprite.Create(Px.Make(w, h, whole, "CSR_SceneIcon"), new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), arrow.pixelsPerUnit);
            sp.hideFlags = HideFlags.DontUnloadUnusedAsset;
            sp.name = "CSR_SceneIcon";
            return sp;
        }

        // ------------------------------------------------------------ the scene
        static void PlayScene()
        {
            var gm = GameManager.instance;
            if (_scene || gm == null || !ReplayManager.IsReplay()) return;
            if (Time.unscaledTime - _sceneSince < 0.5f) return;         // one click too many on the arrow
            _scene = true;
            UiParts.Sfx(AudioManager.PlayOutGameDecideClick);
            gm.StartCoroutine(Scene(gm, ReplayManager.Instance).WrapToIl2Cpp());
        }

        static IEnumerator Scene(GameManager gm, ReplayManager rm)
        {
            bool murder = EndedInMurder(rm.savedResultInfo);
            var (killerName, targetName) = Roles(rm);
            Pawn killer = Find(gm, rm, killerName), target = Find(gm, rm, targetName);
            int weapon = Weapon(rm, killerName);
            var item = weapon >= 0 ? ItemManager.Instance.GetItem(ref weapon)?.TryCast<WeaponItem>() : null;
            // (Sherlock's scene is also for a villain who never had a weapon: the game's own stand-in)
            if (item == null && !murder) item = gm.defaultWeapon?.TryCast<WeaponItem>();
            if (killer == null || target == null || item == null)
            {
                Plugin.L.LogWarning("[Replays] ending: " + killerName + ", " + targetName + ", weapon " + weapon + " not found");
                _scene = false;
                yield break;
            }
            Plugin.L.LogInfo("[Replays] ending: " + killerName + (murder ? " kills " : " is stopped from killing ") + targetName +
                             " with " + item.name);

            var (killerWas, targetWas) = (gm.killerPawn, gm.targetPawn);
            var (itemWas, itemIdWas) = (killer.weaponItem, killer.weaponItemId);
            string music = AudioManager.PlayingBgmName;
            var sounds = new List<string>();
            foreach (var s in AudioManager.PlayingBGSet) sounds.Add(s);
            var looks = new List<Drawn>();
            foreach (var c in gm.stage.GetComponentsInChildren<BG_Shader_Controller>(true))
                if (c.BgRenderer != null) looks.Add(new Drawn(c.BgRenderer));
            var parts = new List<(GameObject go, bool on)>();
            foreach (var p in gm.pawns)
            {
                if (p == null) continue;
                foreach (var r in p.GetComponentsInChildren<Renderer>(true)) looks.Add(new Drawn(r));
                foreach (var t in p.GetComponentsInChildren<Transform>(true)) parts.Add((t.gameObject, t.gameObject.activeSelf));
            }
            foreach (var o in gm.stage.GetComponentsInChildren<SearchObject>(true)) parts.Add((o.gameObject, o.gameObject.activeSelf));
            // (the markers of the characters off the screen push each other: where they end depends on where they were. They
            // slide for a moment when their place changes)
            var markers = new List<(PawnNamePanel m, Vector3 at, Quaternion turned, Vector3 place, float time)>();
            foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<PawnNamePanel>()))
            {
                var m = o.Cast<PawnNamePanel>();
                if (m.rb != null && m.DirectionTransforn != null)
                    markers.Add((m, m.rb.transform.localPosition, m.DirectionTransforn.localRotation, m.prevTargetPoint, m.localTime));
            }
            var loader = AssetLoader.Instance;
            bool pings = rm.isPingDisplay, off = false;
            rm.SetPingDisplay(ref off);
            killer.weaponItem = item;
            killer.weaponItemId = weapon;
            killer.LoadItem(item, false);
            gm.killerPawn = killer;
            gm.targetPawn = target;
            yield return gm.StartCoroutine(murder ? gm.PawnWaitKillSceneCoroutine() : gm.PawnWaitKillPrevendSceneCoroutine());
            // (after a murder, Moriarty's line)
            while (CharaTalkDialogue.IsDisplayDialogue() || CharaTalkDialogue.GetStackDialogueCount() > 0) yield return null;
            while (!FadeManager.Instance.IsCompleted()) yield return null;

            // in the dark, back to the last turn. After a murder the game always leaves the match, so it leaves the scene's
            // objects in it
            for (int i = 0; i < SceneManager.sceneCount; i++)
                foreach (var o in SceneManager.GetSceneAt(i).GetRootGameObjects())
                    if (o.name is "KillCutPrefab" or "p0155_Demo_scene") UnityEngine.Object.Destroy(o);
            var room = target.ownerRoom;
            if (room != null) gm.SetActiveTargetGroupCamera(ref room, ref off);
            killer.SetDispWeapon(false);
            killer.weaponItem = itemWas;
            killer.weaponItemId = itemIdWas;
            gm.killerPawn = killerWas;
            gm.targetPawn = targetWas;
            rm.isPingDisplay = pings;
            UiParts.Sfx(() => AudioManager.SetCutSceneNormalState());
            foreach (var s in sounds) UiParts.Sfx(() => AudioManager.PlayBG(s));
            if (!string.IsNullOrEmpty(music)) UiParts.Sfx(() => AudioManager.PlayBGM("Play_" + music));    // (it is kept without the "Play_")
            yield return null;
            // (both scenes have a loader of their own that takes the place of the game's: gone with them, nothing would load
            // any more, the scene itself a second time included)
            AssetLoader.instance = loader;
            rm.replayTurnPre = -1;                                      // shows the turn again
            yield return null;
            yield return null;
            while (CameraManager.Instance.IsCinemachineBlending()) yield return null;
            // the scene leaves the rooms and the characters grey, the villain hidden, every search light on (the used ones
            // too), and the command phase's outlines
            foreach (var l in looks) l.PutBack();
            foreach (var (go, on) in parts)
                if (go != null && go.activeSelf != on) go.SetActive(on);
            foreach (var (m, at, turned, place, slid) in markers)
            {
                if (m == null) continue;
                m.rb.transform.localPosition = at;
                m.DirectionTransforn.localRotation = turned;
                m.prevTargetPoint = place;
                m.localTime = slid;
            }
            bool outline = CameraManager.Instance.isOutline;
            CameraManager.Instance.GetCurrentCamera().SetRenderer(ref outline);
            var black = Color.black;
            float time = 0.5f, clear = 0f;
            FadeManager.Instance.SetFadeInNoneLoad(ref black, ref time, ref clear);
            _scene = false;
        }

        /// <summary>How something is drawn: its materials' values and what is set over them.</summary>
        sealed class Drawn
        {
            readonly Renderer _r;
            readonly Material[] _was;
            readonly MaterialPropertyBlock _over;

            internal Drawn(Renderer r)
            {
                _r = r;
                var ms = r.sharedMaterials;
                _was = new Material[ms.Length];
                for (int i = 0; i < _was.Length; i++)
                    if (ms[i] != null) _was[i] = new Material(ms[i]);
                if (r.HasPropertyBlock()) r.GetPropertyBlock(_over = new MaterialPropertyBlock());
            }

            internal void PutBack()
            {
                var ms = _r != null ? _r.sharedMaterials : null;
                for (int i = 0; i < _was.Length; i++)
                {
                    if (_was[i] == null) continue;
                    if (ms != null && i < ms.Length && ms[i] != null) ms[i].CopyPropertiesFromMaterial(_was[i]);
                    UnityEngine.Object.Destroy(_was[i]);
                }
                if (_r != null) _r.SetPropertyBlock(_over);
            }
        }

        static Pawn Find(GameManager gm, ReplayManager rm, string nameId)
        {
            if (nameId == null) return null;
            int i = rm.GetPawnIndexFromNameId(ref nameId);
            return i >= 0 ? gm.GetPawn(ref i) : null;
        }

        /// <summary>The murder scene is over: a replay stays where it is, without the Results screen.</summary>
        static bool BeforeGoToResult(ref Il2CppSystem.Collections.IEnumerator __result)
        {
            if (!_scene) return true;
            __result = Nothing().WrapToIl2Cpp();
            return false;
        }

        static IEnumerator Nothing() { yield break; }

        /// <summary>The murder scene first undoes the match's zoom on the action: a replay has none, and it would leave the
        /// camera on the floor.</summary>
        static bool BeforeRestoreZoom() => !_scene;

        /// <summary>The game counts what a replay shows (the villain identified, this murder) in the player's Steam stats.</summary>
        static bool BeforeCountStat() => !ReplayManager.IsReplay();

        /// <summary>A replay has no log, but the game forgets it for a line closed with its Skip (Moriarty's, after the
        /// murder): with a line in it, the log's button was seen while the replay faded out.</summary>
        static bool BeforeLogLine() => !ReplayManager.IsReplay();
    }
}
