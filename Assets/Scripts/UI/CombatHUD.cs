using UnityEngine;
using UnityEngine.UI;
using Cybertrace.Gameplay;

namespace Cybertrace.UI
{
    /// <summary>
    /// Fight HUD: Alex's health (bottom left), the enemy's health (top centre), the controls,
    /// a red flash when Alex is hit and a warning when the enemy winds up a punch.
    /// Health bars listen to Health.Changed (observer pattern).
    /// </summary>
    public class CombatHUD : MonoBehaviour
    {
        public static CombatHUD Instance { get; private set; }

        /// <summary>True while the fight health bars are on screen (touch controls switch to fight buttons).</summary>
        public bool IsShowing => root != null && root.activeSelf;

        private GameObject root;
        private RectTransform playerFill, enemyFill;
        private Text enemyLabel, warningText;
        private Image hurtFlash;
        private Health playerHealth;
        private EnemyAI enemy;
        private string enemyName;
        private float flashAlpha;

        private void Awake()
        {
            Instance = this;
            UIFactory.Stretch((RectTransform)transform);
            BuildLayout();
            root.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Unsubscribe();
        }

        public void Show(Health player, EnemyAI opponent, string opponentName)
        {
            Unsubscribe();
            playerHealth = player;
            enemy = opponent;
            enemyName = opponentName;
            playerHealth.Changed += OnPlayerChanged;
            playerHealth.Damaged += OnPlayerDamaged;
            enemy.Health.Changed += OnEnemyChanged;
            OnPlayerChanged(playerHealth.Normalized);
            OnEnemyChanged(enemy.Health.Normalized);
            root.SetActive(true);
        }

        public void Hide()
        {
            Unsubscribe();
            root.SetActive(false);
        }

        private void Unsubscribe()
        {
            if (playerHealth != null)
            {
                playerHealth.Changed -= OnPlayerChanged;
                playerHealth.Damaged -= OnPlayerDamaged;
            }
            if (enemy != null) enemy.Health.Changed -= OnEnemyChanged;
        }

        private void OnPlayerChanged(float value) => playerFill.anchorMax = new Vector2(value, 1f);
        private void OnEnemyChanged(float value) => enemyFill.anchorMax = new Vector2(value, 1f);
        private void OnPlayerDamaged(float amount) => flashAlpha = Mathf.Clamp01(amount / 20f) * 0.45f;

        private void Update()
        {
            if (!root.activeSelf) return;
            flashAlpha = Mathf.MoveTowards(flashAlpha, 0f, Time.deltaTime * 1.2f);
            hurtFlash.color = new Color(0.7f, 0.02f, 0.05f, flashAlpha);

            bool warn = enemy != null && enemy.IsWindingUp;
            warningText.gameObject.SetActive(warn);
            enemyLabel.color = warn ? UITheme.Red : UITheme.Text;
            enemyLabel.text = enemyName;
        }

        private void BuildLayout()
        {
            hurtFlash = UIFactory.CreatePanel("HurtFlash", transform, new Color(0.7f, 0.02f, 0.05f, 0f));
            UIFactory.Stretch(hurtFlash.rectTransform);
            hurtFlash.raycastTarget = false;
            root = UIFactory.CreateRect("Combat", transform).gameObject;
            UIFactory.Stretch((RectTransform)root.transform);
            hurtFlash.transform.SetParent(root.transform, true);

            // Enemy bar: top centre
            enemyLabel = UIFactory.CreateText("EnemyName", root.transform, "", 24, TextAnchor.LowerCenter, UITheme.Text, FontStyle.Bold);
            UIFactory.Place(enemyLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(700f, 34f), new Vector2(0f, -40f));
            enemyFill = Bar(root.transform, "EnemyBar", new Vector2(0.5f, 1f), new Vector2(700f, 18f), new Vector2(0f, -80f), UITheme.Red);
            warningText = UIFactory.CreateText("Warning", root.transform, "\u25B2 INCOMING \u2014 BLOCK OR DODGE", 22, TextAnchor.UpperCenter, UITheme.Red, FontStyle.Bold);
            UIFactory.Place(warningText.rectTransform, new Vector2(0.5f, 1f), new Vector2(700f, 30f), new Vector2(0f, -108f));
            warningText.gameObject.SetActive(false);

            // Player bar: bottom left
            Text playerLabel = UIFactory.CreateText("PlayerName", root.transform, "ALEX MORGAN", 22, TextAnchor.LowerLeft, UITheme.Teal, FontStyle.Bold);
            UIFactory.Place(playerLabel.rectTransform, new Vector2(0f, 0f), new Vector2(520f, 30f), new Vector2(48f, 92f));
            playerFill = Bar(root.transform, "PlayerBar", new Vector2(0f, 0f), new Vector2(520f, 20f), new Vector2(48f, 64f), UITheme.Teal);

            Text keys = UIFactory.CreateText("Controls", root.transform,
                "LEFT MOUSE  Punch     \u2022     HOLD RIGHT MOUSE  Block     \u2022     Q  Dodge (+ WASD for direction)",
                20, TextAnchor.LowerRight, UITheme.TextDim);
            UIFactory.Place(keys.rectTransform, new Vector2(1f, 0f), new Vector2(1100f, 30f), new Vector2(-48f, 40f));
        }

        /// <summary>Dark track + coloured fill. Returns the fill (its anchorMax.x = health 0..1).</summary>
        private static RectTransform Bar(Transform parent, string name, Vector2 anchor, Vector2 size, Vector2 offset, Color color)
        {
            Image track = UIFactory.CreatePanel(name, parent, new Color(0.02f, 0.04f, 0.08f, 0.85f));
            UIFactory.Place(track.rectTransform, anchor, size, offset);
            Image fill = UIFactory.CreatePanel("Fill", track.transform, color);
            UIFactory.Area(fill.rectTransform, Vector2.zero, Vector2.one);
            fill.rectTransform.offsetMin = new Vector2(2f, 2f);
            fill.rectTransform.offsetMax = new Vector2(-2f, -2f);
            return fill.rectTransform;
        }
    }
}
