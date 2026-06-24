using UnityEngine;

namespace FarmGame.Terrain.Rendering
{
    [DisallowMultipleComponent]
    public sealed class SimpleControlsMenu : MonoBehaviour
    {
        private static readonly Color PanelColor = new(0.055f, 0.075f, 0.09f, 0.97f);
        private static readonly Color AccentColor = new(0.96f, 0.68f, 0.2f);
        private bool isOpen = true;
        private float previousTimeScale = 1f;

        public static bool BlocksGameplayInput { get; private set; }

        private void Start() => SetOpen(true);

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) SetOpen(!isOpen);
        }

        private void OnDisable()
        {
            if (isOpen) Time.timeScale = previousTimeScale;
            BlocksGameplayInput = false;
        }

        private void SetOpen(bool open)
        {
            if (isOpen == open && BlocksGameplayInput == open) return;
            isOpen = open;
            BlocksGameplayInput = open;

            if (open)
            {
                previousTimeScale = Time.timeScale;
                Time.timeScale = 0f;
            }
            else
            {
                Time.timeScale = previousTimeScale;
            }
        }

        private void OnGUI()
        {
            if (!isOpen)
            {
                DrawClosedHint();
                return;
            }

            GUIStyle overlay = new(GUI.skin.box);
            overlay.normal.background = Texture2D.whiteTexture;
            GUI.color = new Color(0f, 0f, 0f, 0.62f);
            GUI.Box(new Rect(0f, 0f, Screen.width, Screen.height), GUIContent.none, overlay);
            GUI.color = Color.white;

            float width = Mathf.Min(760f, Screen.width - 40f);
            float height = Mathf.Min(610f, Screen.height - 40f);
            Rect panel = new((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
            DrawPanel(panel);
        }

        private void DrawPanel(Rect panel)
        {
            GUIStyle panelStyle = new(GUI.skin.box);
            panelStyle.normal.background = Texture2D.whiteTexture;
            GUI.color = PanelColor;
            GUI.Box(panel, GUIContent.none, panelStyle);
            GUI.color = Color.white;

            GUIStyle title = new(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            title.normal.textColor = AccentColor;
            GUIStyle subtitle = new(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.MiddleCenter };
            subtitle.normal.textColor = new Color(0.72f, 0.8f, 0.84f);
            GUI.Label(new Rect(panel.x + 20f, panel.y + 18f, panel.width - 40f, 40f), "FARMER CAMP", title);
            GUI.Label(new Rect(panel.x + 20f, panel.y + 55f, panel.width - 40f, 26f), "Controles e ações do personagem", subtitle);

            float gap = 14f;
            float columnWidth = (panel.width - 54f - gap) * 0.5f;
            float left = panel.x + 27f;
            float right = left + columnWidth + gap;
            float top = panel.y + 100f;

            DrawSection(new Rect(left, top, columnWidth, 176f), "MOVIMENTO",
                ("A / D  ou  ← / →", "Andar"),
                ("Espaço / W / ↑", "Pular"),
                ("Mouse", "Apontar para um bloco"));

            DrawSection(new Rect(right, top, columnWidth, 176f), "FERRAMENTAS",
                ("Mouse esquerdo", "Segurar para minerar"),
                ("Mouse direito", "Colocar bloco"),
                ("1 / 2", "Selecionar terra / pedra"),
                ("Tab", "Trocar frente / fundo"));

            DrawSection(new Rect(left, top + 190f, columnWidth, 198f), "MODO CRIATIVO",
                ("F4", "Ativar ou desativar"),
                ("W A S D", "Voar livremente"),
                ("Shift", "Acelerar o voo"),
                ("Home", "Voltar à superfície"));

            DrawSection(new Rect(right, top + 190f, columnWidth, 198f), "SANDBOX",
                ("R", "Gerar um mundo novo"),
                ("F3", "Exibir mapas de depuração"),
                ("T", "Testar alteração de bloco"),
                ("Esc", "Abrir ou fechar este menu"));

            GUIStyle button = new(GUI.skin.button) { fontSize = 18, fontStyle = FontStyle.Bold };
            float buttonWidth = Mathf.Min(280f, panel.width - 54f);
            if (GUI.Button(new Rect(panel.center.x - buttonWidth * 0.5f, panel.yMax - 75f, buttonWidth, 44f), "CONTINUAR", button))
                SetOpen(false);
        }

        private static void DrawSection(Rect rect, string heading, params (string Key, string Action)[] rows)
        {
            GUIStyle box = new(GUI.skin.box);
            GUI.Box(rect, GUIContent.none, box);

            GUIStyle headingStyle = new(GUI.skin.label) { fontSize = 17, fontStyle = FontStyle.Bold };
            headingStyle.normal.textColor = AccentColor;
            GUI.Label(new Rect(rect.x + 14f, rect.y + 9f, rect.width - 28f, 24f), heading, headingStyle);

            GUIStyle keyStyle = new(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold };
            keyStyle.normal.textColor = Color.white;
            GUIStyle actionStyle = new(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleRight };
            actionStyle.normal.textColor = new Color(0.76f, 0.83f, 0.87f);

            float y = rect.y + 42f;
            foreach ((string key, string action) in rows)
            {
                GUI.Label(new Rect(rect.x + 14f, y, rect.width * 0.48f, 25f), key, keyStyle);
                GUI.Label(new Rect(rect.x + rect.width * 0.42f, y, rect.width * 0.54f - 14f, 25f), action, actionStyle);
                y += 30f;
            }
        }

        private static void DrawClosedHint()
        {
            GUIStyle hint = new(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight };
            hint.normal.textColor = Color.white;
            GUI.Label(new Rect(Screen.width - 250f, Screen.height - 36f, 230f, 24f), "Esc  •  Controles", hint);
        }
    }
}
