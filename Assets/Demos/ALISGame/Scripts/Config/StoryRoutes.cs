using System;
using System.Collections.Generic;
using UnityEngine;

namespace SkyDeck
{
    public enum StoryCue { Follow, Enter, Clear, Wave, BeforeExit, Archive, Console, Map }
    public enum StoryCondition { Always, BeforeDash, AfterDash, BossAlive, HasPower, TrialWon, Seen }
    public enum LessonGate { None, Sample, TestShot, Bridge }
    public enum StoryAction { None, Aim, Bullets, End }

    [Serializable]
    public sealed class StoryRoute
    {
        [Tooltip("对应 Dialogue.json 中的位置，从 1 开始。也是存档位。")]
        public int id;
        [Tooltip("实际游戏房间，与对白中说话人所在地点独立。")]
        public int area;
        public StoryCue cue;
        public StoryCondition condition;
        public int prerequisite;
        [Tooltip("Wave 填已完成的波次，从 1 开始。BeforeExit 填出口目的地。")]
        public int argument;
        public LessonGate gate;
        [Tooltip("对白结束后立即播放的段落，0 为无。")]
        public int next;
        [Tooltip("波间教学完成后播放的段落，0 为无。")]
        public int afterLesson;
        public StoryAction action;
        [TextArea] public string hint;
        public float duration = 5;
        public bool bossCamera;
        public bool Matches(Progress p) => condition switch
        {
            StoryCondition.BeforeDash => !p.dash,
            StoryCondition.AfterDash => p.dash,
            StoryCondition.BossAlive => !p.won,
            StoryCondition.HasPower => p.HasPower,
            StoryCondition.TrialWon => p.TrialWon,
            StoryCondition.Seen => p.book.Seen(prerequisite),
            _ => true
        };
    }

    public sealed class StoryRoutes : ScriptableObject
    {
        public StoryRoute[] entries;
        public static StoryRoutes Load() => Resources.Load<StoryRoutes>("ALISGame/Chapter/Routes");
        public StoryRoute ById(int id)
        {
            if (id != 0) foreach (var r in entries) if (r.id == id) return r;
            return null;
        }
        public StoryRoute Match(StoryCue cue, int area, Progress p, int argument = 0)
        {
            foreach (var r in entries)
                if (r.area == area && r.cue == cue && r.argument == argument && r.Matches(p)) return r;
            return null;
        }
        public bool Validate(out string error)
        {
            var file = Resources.Load<TextAsset>("ALISGame/Chapter/Dialogue");
            var scenes = file ? JsonUtility.FromJson<DialogueData>(file.text)?.scenes : null;
            error = "剧情配置必须与对白逐段对应，存档最多支持 30 段";
            if (scenes == null || entries == null || entries.Length != scenes.Length || Array.Exists(entries, r => r == null) || entries.Length > 30) return false;
            var ids = new HashSet<int>();
            var links = new HashSet<int>();
            foreach (var r in entries)
            {
                if (r == null || r.id < 1 || r.id > scenes.Length || !ids.Add(r.id) ||
                    scenes[r.id-1]?.lines == null || scenes[r.id-1].lines.Length == 0) return false;
                error = $"剧情 {r.id} 的房间、条件或教学波次无效";
                if (!Enum.IsDefined(typeof(StoryCue), r.cue) || !Enum.IsDefined(typeof(StoryCondition), r.condition) ||
                    !Enum.IsDefined(typeof(LessonGate), r.gate) || !Enum.IsDefined(typeof(StoryAction), r.action)) return false;
                if (r.area < 0 || r.area > Sector.Trial || (r.hint?.Length > 0 && !(r.duration > 0))) return false;
                if (r.condition == StoryCondition.Seen && (ById(r.prerequisite) == null || r.prerequisite == r.id)) return false;
                if (r.cue == StoryCue.Wave)
                {
                    if (r.area == Sector.Trial || r.argument <= 0 || r.argument >= ChapterWaves.GroupsIn(r.area)
                        || (r.gate == LessonGate.Bridge && r.area != 4)) return false;
                }
                else if (r.gate != LessonGate.None || r.afterLesson != 0 ||
                    (r.cue == StoryCue.BeforeExit ? r.argument < 0 || r.argument > Sector.Trial : r.argument != 0)) return false;
                error = $"剧情 {r.id} 存在重复触发条件或无效接续";
                if (r.cue != StoryCue.Follow && Array.Exists(entries, s => s != r && s.area == r.area && s.cue == r.cue &&
                    s.argument == r.argument && (s.condition == StoryCondition.Always || r.condition == StoryCondition.Always ||
                    s.condition == r.condition && (r.condition != StoryCondition.Seen || s.prerequisite == r.prerequisite)))) return false;
                foreach (int target in new[] { r.next, r.afterLesson })
                {
                    if (target == 0) continue;
                    var t = ById(target);
                    if (t == null || t.cue != StoryCue.Follow || t.area != r.area || !links.Add(target)) return false;
                }
                int hops = 0;
                for (var node = r; node != null; node = ById(node.next)) if (++hops > entries.Length) return false;
            }
            error = "有接续段落没有来源";
            foreach (var r in entries) if (r.cue == StoryCue.Follow && !links.Contains(r.id)) return false;
            error = null;
            return true;
        }
    }
}
