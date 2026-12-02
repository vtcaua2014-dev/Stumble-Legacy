using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;

public sealed class LegacyPrototype : MonoBehaviour
{
    const string MenuScene = "menu";
    static readonly string[] MapScenes = { "level1_whirly", "level8_honey", "level3_ice", "level5_pivot", "level14_slide" };
    static readonly string[] MapNames = { "Pista Giratória", "Montanha do Mel", "Pista de Gelo", "Plataformas Giratórias", "Escorregador" };
    readonly List<Runner> runners = new List<Runner>();
    GameObject player;
    Camera followCamera;
    bool running;
    bool showTournaments;
    bool showCustomGames;
    bool showRankings;
    int selectedTournament;
    bool enteredTournament;
    bool showProfile;
    bool showAdmin;
    string nickname = "Stumbler";
    string accountId = "";
    string tournamentTitle = "";
    string tournamentMap = "";
    int customPlayerCount = 16;
    int customRounds = 3;
    bool customFillBots = true;
    string customRoomCode = "";
    string customRoomStatus = "Servidor local não conectado.";
    bool localRoomStarted;
    int selectedMap;
    float finishZ;
    bool hasFinishLine;
    Texture2D brandLogo;
    string updateMessage = "";
    string status = "";

    readonly string[] tournamentNames = { "Copa Queda Livre", "Sprint da Coroa", "Desafio Eliminatório" };
    readonly string[] tournamentMaps = { "Pista Giratória", "Montanha do Mel", "Arena das Plataformas" };
    readonly string[] tournamentTimes = { "HOJE  •  19:30", "HOJE  •  21:00", "AMANHÃ  •  18:00" };
    readonly string[] tournamentRewards = { "1º  500 fichas   •   2º–3º  200 fichas", "1º  Coroa dourada   •   Top 5  300 fichas", "1º  800 fichas   •   Top 10  150 fichas" };

    sealed class Runner { public GameObject body; public bool bot; public bool done; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void EnsureRuntime()
    {
        var runtime = FindOne<LegacyPrototype>();
        if (runtime == null)
        {
            var host = new GameObject("Stumble Legacy Offline Runtime");
            runtime = host.AddComponent<LegacyPrototype>();
        }
        DontDestroyOnLoad(runtime.gameObject);
        DisableRecoveredBehaviours();
    }

    void Start()
    {
        brandLogo = Resources.Load<Texture2D>("StumbleLegacy/BrandLogo");
        ShowMenu();
    }

    void ShowMenu()
    {
        if (SceneManager.GetActiveScene().name != MenuScene && Application.CanStreamedLevelBeLoaded(MenuScene))
            SceneManager.LoadScene(MenuScene);
        followCamera = null;
        foreach (var r in runners) if (r.body) Destroy(r.body);
        runners.Clear();
        running = false;
        showTournaments = false;
        showCustomGames = false;
        showRankings = false;
        enteredTournament = false;
        showProfile = false;
        showAdmin = false;
        status = "";
    }

    void Begin()
    {
        if (!Resources.Load<GameObject>("StumbleLegacy/PlayerTile"))
        {
            status = "Importe o prefab PlayerTile da exportação AssetRipper para iniciar a fase recuperada.";
            return;
        }
        if (!Application.CanStreamedLevelBeLoaded(MapScenes[selectedMap]))
        {
            status = "A cena AssetRipper não está no Build Settings: " + MapScenes[selectedMap];
            return;
        }
        StartCoroutine(LoadRecoveredMap());
    }

    IEnumerator LoadRecoveredMap()
    {
        status = "Carregando a fase recuperada...";
        foreach (var runner in runners) if (runner.body) Destroy(runner.body);
        runners.Clear();
        running = false;
        var load = SceneManager.LoadSceneAsync(MapScenes[selectedMap], LoadSceneMode.Single);
        if (load == null) { status = "Não foi possível carregar a fase."; yield break; }
        yield return load;

        DisableRecoveredBehaviours();
        Bounds course = GetCourseBounds();
        Vector3 start = new Vector3(course.center.x, Mathf.Max(course.min.y + 2f, 1f), course.min.z + 2f);
        finishZ = course.max.z - 2f;
        hasFinishLine = finishZ > start.z + 5f;

        player = MakeRunner("Jogador", start);
        if (!player) { status = "Não foi possível instanciar o modelo recuperado do personagem."; yield break; }
        runners.Add(new Runner { body = player });
        int playerCount = showCustomGames ? customPlayerCount : 16;
        int botCount = Mathf.Clamp(playerCount - 1, 1, 31);
        for (int i = 0; i < botCount; i++)
        {
            Vector3 spawn = start + new Vector3(((i % 8) - 3.5f) * 1.05f, 0, -1.4f - (i / 8) * 1.2f);
            runners.Add(new Runner { body = MakeRunner("Bot " + (i + 1), spawn), bot = true });
        }

        Camera[] sceneCameras = FindMany<Camera>();
        foreach (var sceneCamera in sceneCameras) sceneCamera.enabled = false;
        var cameraObject = new GameObject("Stumble Legacy Follow Camera");
        followCamera = cameraObject.AddComponent<Camera>();
        followCamera.backgroundColor = new Color(.16f, .28f, .45f);
        followCamera.clearFlags = CameraClearFlags.Skybox;
        cameraObject.AddComponent<AudioListener>();
        running = true;
        status = "CORRA ATÉ O FIM DA FASE  •  ESC PARA VOLTAR";
    }

    static void DisableRecoveredBehaviours()
    {
        foreach (var behaviour in Resources.FindObjectsOfTypeAll<MonoBehaviour>())
            if (behaviour && behaviour.gameObject.scene.IsValid() && !(behaviour is LegacyPrototype)) behaviour.enabled = false;
    }

    static Bounds GetCourseBounds()
    {
        Renderer[] renderers = FindMany<Renderer>();
        if (renderers.Length == 0) return new Bounds(Vector3.zero, new Vector3(10, 4, 80));
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    GameObject MakeRunner(string label, Vector3 position)
    {
        var prefab = Resources.Load<GameObject>("StumbleLegacy/PlayerTile");
        GameObject body = null;
        if (prefab)
        {
            var container = Instantiate(prefab);
            var model = container.transform.Find("MenuCharacter/StumbleGuys_PlayerNEW");
            if (model) { body = Instantiate(model.gameObject); body.transform.localScale = Vector3.one; }
            Destroy(container);
        }
        if (!body) return null;
        body.name = label;
        body.transform.position = position;
        foreach (var behaviour in body.GetComponentsInChildren<MonoBehaviour>(true)) behaviour.enabled = false;
        var collider = body.GetComponent<Collider>();
        if (!collider) { var capsule = body.AddComponent<CapsuleCollider>(); capsule.height = 1.6f; capsule.radius = .42f; capsule.center = Vector3.up * .8f; }
        var rb = body.GetComponent<Rigidbody>();
        if (!rb) rb = body.AddComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezeRotation;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        return body;
    }

    static T FindOne<T>() where T : UnityEngine.Object
    {
#if UNITY_6000_0_OR_NEWER
        return FindAnyObjectByType<T>();
#else
        return FindObjectOfType<T>();
#endif
    }

    static T[] FindMany<T>() where T : UnityEngine.Object
    {
#if UNITY_6000_0_OR_NEWER
        return FindObjectsByType<T>(FindObjectsInactive.Exclude);
#else
        return FindObjectsOfType<T>();
#endif
    }

    static Vector3 GetVelocity(Rigidbody body)
    {
#if UNITY_6000_0_OR_NEWER
        return body.linearVelocity;
#else
        return body.velocity;
#endif
    }

    static void SetVelocity(Rigidbody body, Vector3 velocity)
    {
#if UNITY_6000_0_OR_NEWER
        body.linearVelocity = velocity;
#else
        body.velocity = velocity;
#endif
    }

    static bool RequestFailed(UnityWebRequest request)
    {
#if UNITY_2020_2_OR_NEWER
        return request.result != UnityWebRequest.Result.Success;
#else
        return request.isNetworkError || request.isHttpError;
#endif
    }

    void Update()
    {
        if (!running) { if (Input.GetKeyDown(KeyCode.Return)) Begin(); else if (Input.GetKeyDown(KeyCode.Escape) && runners.Count>0) ShowMenu(); return; }
        var rb=player.GetComponent<Rigidbody>();
        Vector3 input=new Vector3(Input.GetAxisRaw("Horizontal"),0,Input.GetAxisRaw("Vertical")).normalized;
        rb.AddForce(new Vector3(input.x*22,0,input.z*22),ForceMode.Acceleration);
        Vector3 v=GetVelocity(rb); Vector3 planar=new Vector3(v.x,0,v.z); if(planar.magnitude>7) { planar=planar.normalized*7; SetVelocity(rb,new Vector3(planar.x,v.y,planar.z)); }
        if(Input.GetKeyDown(KeyCode.Space) && Physics.Raycast(player.transform.position,Vector3.down,1.08f)) rb.AddForce(Vector3.up*6,ForceMode.Impulse);
        foreach(var r in runners) if(r.bot && !r.done) { var b=r.body.GetComponent<Rigidbody>(); b.AddForce(Vector3.forward*(10+Mathf.Sin(Time.time+r.body.transform.position.x)*3),ForceMode.Acceleration); Vector3 botVelocity=GetVelocity(b); if(botVelocity.z>4) SetVelocity(b,new Vector3(botVelocity.x,botVelocity.y,4)); }
        followCamera.transform.position=Vector3.Lerp(followCamera.transform.position,player.transform.position+new Vector3(0,7,-9),Time.deltaTime*4);
        followCamera.transform.LookAt(player.transform.position+Vector3.up);
        foreach(var r in runners) if(!r.done && hasFinishLine && r.body.transform.position.z>=finishZ) { r.done=true; if(!r.bot) { status="CLASSIFICADO!  •  ESC PARA VOLTAR"; running=false; } }
        if(player.transform.position.y < -5) { status="ELIMINATED  •  ESC TO MENU"; running=false; }
    }

    void OnGUI()
    {
        if (running)
        {
            GUI.color = Color.white;
            GUIStyle hud = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            GUI.Label(new Rect(Screen.width * .2f, 20, Screen.width * .6f, 150), status, hud);
            int qualified = 0; foreach (var r in runners) if (r.done) qualified++;
            GUI.Label(new Rect(20, 20, 350, 50), $"QUALIFIED  {qualified} / 5");
            return;
        }

        DrawLegacyMenu();
    }

    void DrawLegacyMenu()
    {
        float scale = Mathf.Clamp(Screen.height / 900f, .72f, 1.2f);
        float panelW = Mathf.Min(900 * scale, Screen.width - 36);
        float left = (Screen.width - panelW) * .5f;
        GUIStyle title = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(38 * scale), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
        GUIStyle subtitle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(15 * scale), alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(.83f,.87f,.95f) } };
        GUIStyle button = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(16 * scale), fontStyle = FontStyle.Bold, fixedHeight = 46 * scale };
        GUIStyle section = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(22 * scale), fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
        GUIStyle body = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(14 * scale), wordWrap = true, normal = { textColor = new Color(.88f,.9f,.94f) } };

        GUI.color = new Color(.055f,.09f,.16f,.96f);
        GUI.Box(new Rect(left, 22 * scale, panelW, Screen.height - 44 * scale), GUIContent.none);
        GUI.color = Color.white;
        if (brandLogo) GUI.DrawTexture(new Rect(left + (panelW - 78 * scale) * .5f, 24 * scale, 78 * scale, 78 * scale), brandLogo, ScaleMode.ScaleToFit, true);
        else GUI.Label(new Rect(left + 20, 35 * scale, panelW - 40, 55 * scale), "STUMBLE LEGACY", title);
        GUI.Label(new Rect(left + 20, 100 * scale, panelW - 40, 24 * scale), "0.1.0 ALPHA     •     CORRIDAS, DESAFIOS E TORNEIOS", subtitle);

        float navY = 130 * scale;
        float navW = (panelW - 100) / 5f;
        if (GUI.Button(new Rect(left + 20, navY, navW, 44 * scale), "JOGAR", button)) { showTournaments = false; showCustomGames = false; showRankings = false; showProfile = false; showAdmin = false; }
        if (GUI.Button(new Rect(left + 30 + navW, navY, navW, 44 * scale), "TORNEIOS", button)) { showTournaments = true; showCustomGames = false; showRankings = false; showProfile = false; showAdmin = false; }
        if (GUI.Button(new Rect(left + 40 + navW * 2, navY, navW, 44 * scale), "PERSONALIZADA", button)) { showCustomGames = true; showTournaments = false; showRankings = false; showProfile = false; showAdmin = false; }
        if (GUI.Button(new Rect(left + 50 + navW * 3, navY, navW, 44 * scale), "RANKING", button)) { showRankings = true; showTournaments = false; showCustomGames = false; showProfile = false; showAdmin = false; }
        if (GUI.Button(new Rect(left + 60 + navW * 4, navY, navW, 44 * scale), "PERFIL", button)) { showProfile = true; showTournaments = false; showCustomGames = false; showRankings = false; showAdmin = false; }
        GUI.color = new Color(1f,.55f,.08f);
        int selectedNav = showProfile ? 4 : showRankings ? 3 : showCustomGames ? 2 : showTournaments ? 1 : 0;
        GUI.DrawTexture(new Rect(left + 20 + selectedNav * (navW + 10), navY + 42 * scale, navW, 4 * scale), Texture2D.whiteTexture);
        GUI.color = Color.white;

        if (showAdmin)
        {
            DrawTournamentAdmin(left, panelW, navY, scale, section, body, button);
        }
        else if (showCustomGames)
        {
            GUI.Label(new Rect(left + 38, navY + 65 * scale, panelW - 76, 42 * scale), "PARTIDA PERSONALIZADA", section);
            GUI.Label(new Rect(left + 38, navY + 108 * scale, panelW - 76, 50 * scale), "Monte uma sala privada, escolha as regras e compartilhe o código com seus amigos.", body);
            GUI.Label(new Rect(left + 38, navY + 170 * scale, panelW - 76, 30 * scale), "JOGADORES", section);
            if (GUI.Button(new Rect(left + 38, navY + 207 * scale, 58 * scale, 40 * scale), "−", button)) customPlayerCount = Mathf.Max(2, customPlayerCount - 1);
            GUI.Label(new Rect(left + 108 * scale, navY + 207 * scale, 120 * scale, 40 * scale), customPlayerCount + " jogadores", new GUIStyle(body) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold });
            if (GUI.Button(new Rect(left + 236 * scale, navY + 207 * scale, 58 * scale, 40 * scale), "+", button)) customPlayerCount = Mathf.Min(32, customPlayerCount + 1);
            GUI.Label(new Rect(left + 38, navY + 270 * scale, panelW - 76, 30 * scale), "RODADAS", section);
            if (GUI.Button(new Rect(left + 38, navY + 307 * scale, 58 * scale, 40 * scale), "−", button)) customRounds = Mathf.Max(1, customRounds - 1);
            GUI.Label(new Rect(left + 108 * scale, navY + 307 * scale, 120 * scale, 40 * scale), customRounds + " rodadas", new GUIStyle(body) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold });
            if (GUI.Button(new Rect(left + 236 * scale, navY + 307 * scale, 58 * scale, 40 * scale), "+", button)) customRounds = Mathf.Min(3, customRounds + 1);
            if (GUI.Button(new Rect(left + 38, navY + 366 * scale, panelW - 76, 42 * scale), "PREENCHER VAGAS COM BOTS: " + (customFillBots ? "SIM" : "NÃO"), button)) customFillBots = !customFillBots;
            GUI.Label(new Rect(left + 38, navY + 416 * scale, panelW - 76, 44 * scale), "Mapas disponíveis: Pista Giratória, Montanha do Mel e Arena das Plataformas. Partida demonstrativa, sem rede.", body);
            GUI.enabled = string.IsNullOrEmpty(customRoomCode);
            if (GUI.Button(new Rect(left + 38, navY + 470 * scale, panelW - 76, 50 * scale), "CRIAR SALA LOCAL COM BOTS", button)) StartCoroutine(CreateLocalBotRoom());
            GUI.enabled = true;
            if (!string.IsNullOrEmpty(customRoomCode))
            {
                GUI.Label(new Rect(left + 38, navY + 526 * scale, panelW - 76, 40 * scale), "CÓDIGO  " + customRoomCode + "   •   " + customRoomStatus, body);
                if (!localRoomStarted && GUI.Button(new Rect(left + 38, navY + 570 * scale, panelW - 76, 44 * scale), "INICIAR SIMULAÇÃO", button)) StartCoroutine(StartLocalBotRace());
            }
            GUI.Label(new Rect(left + 38, navY + 624 * scale, panelW - 76, 32 * scale), "FASE RECUPERADA", section);
            if (GUI.Button(new Rect(left + 38, navY + 660 * scale, 58 * scale, 40 * scale), "−", button)) selectedMap = (selectedMap + MapNames.Length - 1) % MapNames.Length;
            GUI.Label(new Rect(left + 108 * scale, navY + 660 * scale, 240 * scale, 40 * scale), MapNames[selectedMap], new GUIStyle(body) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold });
            if (GUI.Button(new Rect(left + 356 * scale, navY + 660 * scale, 58 * scale, 40 * scale), "+", button)) selectedMap = (selectedMap + 1) % MapNames.Length;
        }
        else if (showRankings)
        {
            GUI.Label(new Rect(left + 38, navY + 65 * scale, panelW - 76, 42 * scale), "RANKING DE TORNEIOS", section);
            GUI.Label(new Rect(left + 38, navY + 108 * scale, panelW - 76, 40 * scale), "TEMPORADA 01  •  classificação por torneios vencidos", body);
            string[] players = { "CoroaLaranja", "SkyRunner", "PixelDash", nickname };
            int[] wins = { 12, 9, 7, 0 };
            for (int i = 0; i < players.Length; i++)
            {
                float y = navY + (164 + i * 58) * scale;
                GUI.color = i == 0 ? new Color(.35f,.24f,.08f) : new Color(.1f,.15f,.23f);
                GUI.Box(new Rect(left + 38, y, panelW - 76, 48 * scale), GUIContent.none);
                GUI.color = Color.white;
                GUI.Label(new Rect(left + 54, y + 4, 70 * scale, 40 * scale), "#" + (i + 1), new GUIStyle(section) { fontSize = Mathf.RoundToInt(18 * scale) });
                GUI.Label(new Rect(left + 130 * scale, y + 4, panelW - 250 * scale, 40 * scale), players[i], body);
                GUI.Label(new Rect(left + panelW - 168 * scale, y + 4, 110 * scale, 40 * scale), wins[i] + " vitórias", new GUIStyle(body) { alignment = TextAnchor.MiddleRight, fontStyle = FontStyle.Bold });
            }
            GUI.Label(new Rect(left + 38, navY + 420 * scale, panelW - 76, 55 * scale), "Classificação demonstrativa. O ranking real precisa registrar vitórias validadas no servidor para evitar resultados falsos.", body);
        }
        else if (showProfile)
        {
            GUI.Label(new Rect(left + 38, navY + 70 * scale, panelW - 76, 42 * scale), "SEU NICKNAME", section);
            nickname = GUI.TextField(new Rect(left + 38, navY + 122 * scale, panelW - 76, 42 * scale), nickname, 20);
            var preview = new GUIStyle(section) { richText = true, fontSize = Mathf.RoundToInt(32 * scale) };
            GUI.Label(new Rect(left + 38, navY + 176 * scale, panelW - 76, 56 * scale), BuildAnimatedNickname(nickname), preview);
            GUI.Label(new Rect(left + 38, navY + 238 * scale, panelW - 76, 60 * scale), "Gradiente animado e efeito glitch são visuais e locais neste protótipo. A sincronização multiplayer virá depois.", body);
            GUI.Label(new Rect(left + 38, navY + 320 * scale, panelW - 76, 42 * scale), "ID DA CONTA  •  1 A 4 NÚMEROS", section);
            accountId = GUI.TextField(new Rect(left + 38, navY + 370 * scale, panelW - 76, 42 * scale), accountId, 4);
            if (GUI.Button(new Rect(left + 38, navY + 430 * scale, panelW - 76, 46 * scale), "ABRIR PAINEL DE TORNEIOS", button))
            {
                if (IsValidAccountId(accountId)) { showAdmin = true; showProfile = false; }
                else updateMessage = "Informe um ID numérico de 1 a 4 dígitos.";
            }
            if (!string.IsNullOrEmpty(updateMessage)) GUI.Label(new Rect(left + 38, navY + 484 * scale, panelW - 76, 40 * scale), updateMessage, body);
        }
        else if (!showTournaments)
        {
            GUI.Label(new Rect(left + 38, navY + 72 * scale, panelW - 76, 42 * scale), "Pronto para a próxima corrida?", section);
            GUI.Label(new Rect(left + 38, navY + 118 * scale, panelW - 76, 68 * scale), "Entre numa partida offline contra bots ou confira os torneios da comunidade.", body);
            GUI.Label(new Rect(left + 38, navY + 178 * scale, panelW - 76, 32 * scale), "FASE  •  " + MapNames[selectedMap], new GUIStyle(body) { fontStyle = FontStyle.Bold });
            if (GUI.Button(new Rect(left + 38, navY + 216 * scale, panelW - 76, 54 * scale), "COMEÇAR CORRIDA OFFLINE", button)) Begin();
            GUI.Label(new Rect(left + 38, navY + 270 * scale, panelW - 76, 45 * scale), "TORNEIOS DA COMUNIDADE", section);
            GUI.Label(new Rect(left + 38, navY + 314 * scale, panelW - 76, 58 * scale), "Eventos casuais e competitivos, com horários, mapas e recompensas. Abra a aba Torneios para ver a programação.", body);
            if (GUI.Button(new Rect(left + 38, navY + 382 * scale, panelW - 76, 48 * scale), "VER TORNEIOS", button)) showTournaments = true;
        }
        else
        {
            GUI.Label(new Rect(left + 38, navY + 65 * scale, panelW - 76, 42 * scale), "TORNEIOS", section);
            GUI.Label(new Rect(left + 38, navY + 103 * scale, panelW - 76, 42 * scale), "Torneios clássicos por chaves: classificação, semifinal e final.", body);
            float gap = 14 * scale;
            float cardW = (panelW - 76 - gap * 2) / 3;
            float cardY = navY + 154 * scale;
            for (int i = 0; i < tournamentNames.Length; i++)
            {
                float x = left + 38 + i * (cardW + gap);
                GUI.color = selectedTournament == i ? new Color(.16f,.25f,.38f) : new Color(.1f,.15f,.23f);
                GUI.Box(new Rect(x, cardY, cardW, 222 * scale), GUIContent.none);
                GUI.color = Color.white;
                if (GUI.Button(new Rect(x + 8, cardY + 8, cardW - 16, 36 * scale), i == selectedTournament ? "SELECIONADO" : "VER DETALHES", button)) selectedTournament = i;
                GUI.Label(new Rect(x + 12, cardY + 53 * scale, cardW - 24, 48 * scale), tournamentNames[i], new GUIStyle(section) { fontSize = Mathf.RoundToInt(17 * scale), wordWrap = true });
                GUI.Label(new Rect(x + 12, cardY + 103 * scale, cardW - 24, 32 * scale), tournamentTimes[i], new GUIStyle(subtitle) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold });
                GUI.Label(new Rect(x + 12, cardY + 137 * scale, cardW - 24, 36 * scale), "MAPA  •  " + tournamentMaps[i], new GUIStyle(body) { fontSize = Mathf.RoundToInt(12 * scale) });
                GUI.Label(new Rect(x + 12, cardY + 176 * scale, cardW - 24, 40 * scale), enteredTournament && i == selectedTournament ? "INSCRITO  •  CHAVE DE 32" : "32 JOGADORES  •  CHAVE ELIMINATÓRIA", new GUIStyle(body) { fontSize = Mathf.RoundToInt(11 * scale), fontStyle = FontStyle.Bold });
            }
            GUI.Label(new Rect(left + 38, cardY + 232 * scale, panelW - 76, 36 * scale), "PREMIAÇÃO  •  " + tournamentRewards[selectedTournament], new GUIStyle(body) { fontStyle = FontStyle.Bold });
            GUI.Label(new Rect(left + 38, cardY + 268 * scale, panelW - 76, 48 * scale), "Formato: 32 participantes → 16 classificados → 8 finalistas → campeão. Inscrições e chaves ainda são demonstrativas.", new GUIStyle(body) { fontSize = Mathf.RoundToInt(12 * scale) });
            if (GUI.Button(new Rect(left + 38, cardY + 322 * scale, panelW - 76, 50 * scale), enteredTournament ? "INSCRIÇÃO CONFIRMADA" : "ENTRAR NO TORNEIO", button)) enteredTournament = true;
            if (GUI.Button(new Rect(left + 38, cardY + 380 * scale, panelW - 76, 42 * scale), "PAINEL DE ORGANIZAÇÃO", button)) { showProfile = true; showTournaments = false; }
        }
        GUI.Label(new Rect(left + 20, Screen.height - 42 * scale, panelW - 40, 26 * scale), "STUMBLE LEGACY  •  PROTÓTIPO OFFLINE", subtitle);
    }

    [System.Serializable]
    sealed class LocalRoomRequest
    {
        public int max_players;
        public int rounds;
        public bool fill_bots;
        public string map;
    }

    [System.Serializable]
    sealed class LocalRoomResponse
    {
        public string code;
        public string status;
        public int bots;
        public int qualified;
        public string error;
    }

    IEnumerator CreateLocalBotRoom()
    {
        customRoomStatus = "Conectando ao simulador...";
        var payload = JsonUtility.ToJson(new LocalRoomRequest { max_players = customPlayerCount, rounds = customRounds, fill_bots = customFillBots, map = MapNames[selectedMap] });
        using (var request = new UnityWebRequest("http://127.0.0.1:8765/rooms", "POST"))
        {
            byte[] body = Encoding.UTF8.GetBytes(payload);
            request.uploadHandler = new UploadHandlerRaw(body);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            yield return request.SendWebRequest();
            if (RequestFailed(request))
            {
                customRoomStatus = "Inicie tools/local_bot_server.py";
                updateMessage = request.error;
                yield break;
            }
            var room = JsonUtility.FromJson<LocalRoomResponse>(request.downloadHandler.text);
            customRoomCode = room.code;
            customRoomStatus = room.bots + " bots prontos";
            localRoomStarted = false;
        }
    }

    IEnumerator StartLocalBotRace()
    {
        using (var request = UnityWebRequest.Post("http://127.0.0.1:8765/rooms/" + customRoomCode + "/start", "{}", "application/json"))
        {
            yield return request.SendWebRequest();
            if (RequestFailed(request))
            {
                customRoomStatus = "Falha ao iniciar: " + request.error;
                yield break;
            }
        }
        localRoomStarted = true;
        Begin();
        yield return StartCoroutine(PollLocalBotRace());
    }

    IEnumerator PollLocalBotRace()
    {
        while (localRoomStarted)
        {
            using (var request = UnityWebRequest.Get("http://127.0.0.1:8765/rooms/" + customRoomCode))
            {
                yield return request.SendWebRequest();
                if (RequestFailed(request))
                {
                    customRoomStatus = "Conexão local perdida";
                    localRoomStarted = false;
                    yield break;
                }
                var room = JsonUtility.FromJson<LocalRoomResponse>(request.downloadHandler.text);
                customRoomStatus = "Bots: " + room.bots + "  •  Qualificados: " + room.qualified;
                if (room.status != "racing" || room.qualified >= customPlayerCount) localRoomStarted = false;
            }
            yield return new WaitForSecondsRealtime(.5f);
        }
    }

    static bool IsValidAccountId(string value)
    {
        if (string.IsNullOrEmpty(value) || value.Length > 4) return false;
        for (int i = 0; i < value.Length; i++) if (!char.IsDigit(value[i])) return false;
        return true;
    }

    string BuildAnimatedNickname(string value)
    {
        if (string.IsNullOrEmpty(value)) value = "Stumbler";
        var result = new StringBuilder();
        int glitchIndex = Mathf.FloorToInt(Time.unscaledTime * 5f) % (value.Length + 1);
        for (int i = 0; i < value.Length; i++)
        {
            float hue = Mathf.Repeat(Time.unscaledTime * .18f + (float)i / Mathf.Max(1, value.Length), 1f);
            Color color = Color.HSVToRGB(hue, .8f, 1f);
            string hex = ColorUtility.ToHtmlStringRGB(color);
            char c = value[i];
            if (i == glitchIndex && Mathf.FloorToInt(Time.unscaledTime * 5f) % 4 == 0) c = "#$%&"[Mathf.FloorToInt(Time.unscaledTime * 11f) % 4];
            result.Append("<color=#").Append(hex).Append(">").Append(c).Append("</color>");
        }
        return result.ToString();
    }

    void DrawTournamentAdmin(float left, float width, float navY, float scale, GUIStyle section, GUIStyle body, GUIStyle button)
    {
        GUI.Label(new Rect(left + 38, navY + 65 * scale, width - 76, 42 * scale), "ORGANIZAR TORNEIO", section);
        GUI.Label(new Rect(left + 38, navY + 110 * scale, width - 76, 64 * scale), "Conta informada: " + accountId + ". O ID identifica a conta; o servidor ainda precisa confirmar a permissão de organizador.", body);
        GUI.Label(new Rect(left + 38, navY + 184 * scale, width - 76, 34 * scale), "NOME DO EVENTO", body);
        tournamentTitle = GUI.TextField(new Rect(left + 38, navY + 218 * scale, width - 76, 40 * scale), tournamentTitle, 36);
        GUI.Label(new Rect(left + 38, navY + 270 * scale, width - 76, 34 * scale), "MAPA", body);
        tournamentMap = GUI.TextField(new Rect(left + 38, navY + 304 * scale, width - 76, 40 * scale), tournamentMap, 36);
        GUI.Label(new Rect(left + 38, navY + 354 * scale, width - 76, 52 * scale), "Criar, editar e iniciar eventos ficará desativado até existir login e autorização no backend. O ID de 1–4 dígitos, sozinho, não concede acesso administrativo.", body);
        GUI.enabled = false;
        GUI.Button(new Rect(left + 38, navY + 412 * scale, width - 76, 48 * scale), "PUBLICAR TORNEIO (BACKEND NECESSÁRIO)", button);
        GUI.enabled = true;
        if (GUI.Button(new Rect(left + 38, navY + 470 * scale, width - 76, 42 * scale), "VOLTAR AOS TORNEIOS", button)) { showAdmin = false; showTournaments = true; }
    }
}

public sealed class Spinner : MonoBehaviour
{
    void FixedUpdate() => transform.Rotate(0, 0, 65 * Time.fixedDeltaTime);
}

