using UnityEngine;

namespace SkyDeck
{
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
        [Tooltip("常驻技能先执行，再按编号执行装备芯片的技能。同一资产只生效一次。")]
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
        void Update() => loop.Tick(new GameInput(view.transform.eulerAngles.y, skills.HasSkills));
    }
}
