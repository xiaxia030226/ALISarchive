using UnityEngine;

namespace SkyDeck
{
    // Scene bindings and the frame loop. Mode-specific state lives with the selected mode.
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
        BattleArena arena;
        IBattleMode mode;
        CombatSkills combat;
        BattleCamera cameraRig;
        PlayerController controller;
        Encounters encounters;
        SkillExecution effects;
        DeckHud hud;
        bool settled;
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
            var chapter = GetComponent<Expedition>();
            arena = new BattleArena(this, chapter);
            combat = new CombatSkills(this, arena, skills);
            cameraRig = new BattleCamera(this, arena, combat);
            encounters = new Encounters(this, arena, combat);
            var damage = new DamageResolver(this, arena, combat, skills);
            effects = new SkillExecution(this, arena, combat, damage);
            mode = chapter ? new ChapterFlow(this, arena, combat, encounters, cameraRig) : new TrainingFlow(this, arena, combat, encounters, cameraRig);
            controller = new PlayerController(this, arena, combat, skills, mode, cameraRig, damage);
            hud = new DeckHud(this, arena, combat, mode);
            mode.Begin();
        }

        void OnDisable() => Cursor.visible = true;
        void Update()
        {
            TickBattle();
            // Drain the queue only after attacks and enemy iteration have finished.
            skills.Resolve(effects, arena.clock, !arena.finished && !arena.loading && combat.hp > 0);
            if (arena.finished && !arena.loading)
            {
                if (!settled)
                    Settle();
                player.Finish(combat.hp > 0, Mathf.Min(Time.deltaTime, .05f));
            }
            else
                settled = false;
            hud.DrawHud();
        }

        void TickBattle()
        {
            if (mode.HandleInput())
                return;
            if (Input.GetKeyDown(KeyCode.H))
                hud.ToggleHelp();
            Cursor.visible = arena.paused || arena.finished || !Application.isFocused;
            if (arena.paused || arena.finished)
                return;
            float real = Mathf.Min(Time.unscaledDeltaTime, .05f);
            float dt = combat.AdvanceCombat(real);
            arena.clock += dt;
            fx.Tick(dt);
            cameraRig.Scroll(Input.mouseScrollDelta.y);
            var input = new BattleInput(view.transform.eulerAngles.y, skills.HasSkills);
            if (!arena.started && !input.startsTraining)
            {
                player.Pose(dt, arena.clock, 0, Vector3.zero, 0, 0, false);
                cameraRig.Follow(0);
                foreach (var e in arena.enemies)
                    encounters.Hover(e, dt);
                return;
            }

            if (!arena.started)
                controller.ResetStride();
            arena.started = true;
            arena.elapsed += real;
            controller.Tick(input, dt, real);
            mode.Tick(dt);
        }

        void Settle()
        {
            combat.ResetCombat(combat.hp <= 0);
            settled = true;
            combat.shake = combat.charge = 0;
            orb.gameObject.SetActive(false);
            arena.ClearRounds();
            fx.Clear();
            cameraRig.Follow(0);
        }
    }
}
