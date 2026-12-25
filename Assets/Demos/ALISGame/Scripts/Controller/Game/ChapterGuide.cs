using System;
using UnityEngine;
using static SkyDeck.BattleMath;

namespace SkyDeck
{
    [Serializable] internal sealed class DialogueLine
    {
        public string name, text;
        public int row, col;
    }
    [Serializable] internal sealed class DialogueScene
    {
        public string id, title, area;
        public DialogueLine[] lines;
    }
    [Serializable] internal sealed class DialogueData { public DialogueScene[] scenes; }

    // Only the opening and boss entrance are part of the campus story.
    internal sealed class ChapterGuide
    {
        readonly DeckBattle scene;
        readonly BattleArena arena;
        readonly ChapterModel chapter;
        readonly PlayerModel player;
        readonly DialogueScene[] script;
        readonly StoryRoutes routes = StoryRoutes.Load();
        public int SceneCount => script.Length;
        public bool BossCamera => routes.ById(Id)?.bossCamera == true;
        public ChapterGuide(DeckBattle scene, BattleArena arena, ChapterModel chapter, PlayerModel player)
        {
            if (!routes.Validate(out string error)) throw new InvalidOperationException(error);
            this.scene = scene;
            this.arena = arena;
            this.chapter = chapter;
            this.player = player;
            script = JsonUtility.FromJson<DialogueData>(Resources.Load<TextAsset>("ALISGame/Chapter/Dialogue").text).scenes;
        }
        Progress State => chapter.State;
        CoreBook B => State.book;
        int reviewId, reviewLine;
        public int Id => reviewId > 0 ? reviewId : B.scene;
        public DialogueScene Scene(int n) => script[n - 1];
        public void Review(int n)
        {
            if (!B.Seen(n)) return;
            elapsed=0;
            reviewId = n;
            reviewLine = scroll = 0;
            history = false;
        }
        public bool Playing => Id != 0;
        public DialogueScene Current => script[Id - 1];
        public int Index => reviewId > 0 ? reviewLine : B.line;
        public bool history;
        public int scroll;
        public bool BlockFire { get; private set; }
        public void CloseFire()=>BlockFire=false;
        float elapsed;
        public void Play(int id)
        {
            if (Playing || B.Seen(id)) return;
            elapsed=0;
            B.scene = id;
            B.line = 0;
            history = false;
            scroll = 0;
            arena.Chapter.Save();
        }
        public void CloseInputs()
        {
            BlockFire = Input.GetMouseButton(0);
            if (!Input.GetMouseButton(1))
            {
                player.Weapon.charge = player.Weapon.fullAge = 0;
                scene.orb.gameObject.SetActive(false);
            }
        }
        public bool HandleDialogue(in GameInput frame)
        {
            if (!Playing) return false;
            Cursor.visible = true;
            if (history)
            {
                scroll = Mathf.Clamp(scroll - Math.Sign(frame.Scroll), 0, Mathf.Max(0, Index - 5));
                if (frame.Pause || frame.Confirm || Input.GetKeyDown(KeyCode.H) || Input.GetMouseButtonDown(0))
                    history = false;
                return true;
            }
            if (frame.Help) { history = true; return true; }
            elapsed+=frame.RealDelta;
            if (elapsed<3.35f && !frame.Pause && !frame.Confirm && !Input.GetKeyDown(KeyCode.Space) && !Input.GetMouseButtonDown(0)) return true;
            elapsed=0;
            if (reviewId > 0)
            {
                if (frame.Pause || ++reviewLine >= Current.lines.Length)
                {
                    reviewId = 0;
                    CloseInputs();
                }
                return true;
            }
            if (!frame.Pause && ++B.line < Current.lines.Length)
            {
                arena.Chapter.Save();
                return true;
            }
            int done = Id;
            B.read |= 1 << done;
            B.scene = B.line = 0;
            CloseInputs();
            arena.Chapter.Save();
            return true;
        }
    }
}
