using UnityEngine;

namespace SkyDeck
{
    // 场景引用入口。启动时组装，之后每帧将输入交给循环，编辑器预览也从这里进入。
    // Serialized scene bindings and Unity lifecycle only.
    public sealed class DeckBattle : MonoBehaviour
    {
        public Gunner player;
        public Texture2D portrait;
        public Camera view;
        public GameObject scout, guard, bolt;
        public Transform orb;
        public PulseFX fx;
        public float moveSpeed = 5.6f, dashCooldown = 1.6f, pulseCooldown = 5;
        public CombatBalance balance;
        [Tooltip("常驻技能图。行为核心由冒险模式的事件系统独立处理。")]
        public SkillGraph[] skillGraphs;
        readonly SkillRuntime skills = new SkillRuntime();
        GameLoop loop;
#if UNITY_EDITOR
        public SkillPlan PreviewSkill => skills.Preview;
        public bool InTraining => !GetComponent<Expedition>();

        public void SetPreview(SkillPlan plan)
        {
            if (InTraining)
                skills.Preview = plan;
        }

#endif
        // 编辑器里绑定的模板只用作复制源，真正参战的实例在各模式开始时创建。
        void Start()
        {
            scout.SetActive(false);
            guard.SetActive(false);
            bolt.SetActive(false);
            if (!balance)
                balance = ScriptableObject.CreateInstance<CombatBalance>();
            loop = GameBootstrap.Build(this, GetComponent<Expedition>(), skills);
        }

        void OnDisable() => Cursor.visible = true;
        // 每帧只采样一次，避免菜单和战斗读到不同的按键状态。
        void Update() => loop.Tick(new GameInput(view.transform.eulerAngles.y, skills.HasSkills, loop.MenuInput()));
    }
}
