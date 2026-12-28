using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace SignalChainLabVR
{
    public class StudioBuild
    {
        public Transform Root;
        public Transform BoardRoot;
        public Transform Table;
        public Transform[] Slots;
        public PedalActor[] Pedals;
        public Transform GuitarJack;
        public Transform AmpJack;
        public CableView Cables;
        public StudioHud Hud;
        public AudioDirector Audio;
        public GuitarChainDsp Dsp;
        public Light KeyLight;
    }

    public static class StudioBuilder
    {
        public static async Task<StudioBuild> Build(StudioApp app)
        {
            var build = new StudioBuild();
            var root = new GameObject("Studio").transform;
            build.Root = root;

            BuildRoom(root, build);
            await BuildBoard(root, build, app);
            BuildHud(root, build, app);
            BuildAudio(root, build);
            return build;
        }

        static void BuildRoom(Transform root, StudioBuild build)
        {
            RenderSettings.ambientLight = new Color(0.18f, 0.16f, 0.15f);
            RenderSettings.fog = false;

            var floor = MaterialUtil.Primitive(PrimitiveType.Cube, "Floor", root, new Vector3(0f, -0.02f, 0.4f), new Vector3(6f, 0.04f, 6f),
                MaterialUtil.ColorMat(new Color(0.28f, 0.2f, 0.14f), 0.05f, 0.25f));
            Object.Destroy(floor.GetComponent<Collider>());
            floor.AddComponent<BoxCollider>();

            Material wall = MaterialUtil.ColorMat(new Color(0.16f, 0.15f, 0.17f), 0.02f, 0.2f);
            MaterialUtil.Primitive(PrimitiveType.Cube, "WallBack", root, new Vector3(0f, 1.4f, 3.2f), new Vector3(6f, 2.8f, 0.08f), wall);
            MaterialUtil.Primitive(PrimitiveType.Cube, "WallLeft", root, new Vector3(-3f, 1.4f, 0.4f), new Vector3(0.08f, 2.8f, 6f), wall);
            MaterialUtil.Primitive(PrimitiveType.Cube, "WallRight", root, new Vector3(3f, 1.4f, 0.4f), new Vector3(0.08f, 2.8f, 6f), wall);
            MaterialUtil.Primitive(PrimitiveType.Cube, "Ceiling", root, new Vector3(0f, 2.8f, 0.4f), new Vector3(6f, 0.06f, 6f),
                MaterialUtil.ColorMat(new Color(0.12f, 0.12f, 0.13f)));

            var table = new GameObject("Table").transform;
            table.SetParent(root, false);
            table.position = new Vector3(0f, 0f, 0.85f);
            build.Table = table;
            Material wood = MaterialUtil.ColorMat(new Color(0.36f, 0.24f, 0.14f), 0.08f, 0.3f);
            MaterialUtil.Primitive(PrimitiveType.Cube, "Top", table, new Vector3(0f, 0.74f, 0f), new Vector3(1.35f, 0.05f, 0.7f), wood);
            MaterialUtil.Primitive(PrimitiveType.Cube, "LegFL", table, new Vector3(-0.6f, 0.36f, 0.28f), new Vector3(0.06f, 0.72f, 0.06f), wood);
            MaterialUtil.Primitive(PrimitiveType.Cube, "LegFR", table, new Vector3(0.6f, 0.36f, 0.28f), new Vector3(0.06f, 0.72f, 0.06f), wood);
            MaterialUtil.Primitive(PrimitiveType.Cube, "LegBL", table, new Vector3(-0.6f, 0.36f, -0.28f), new Vector3(0.06f, 0.72f, 0.06f), wood);
            MaterialUtil.Primitive(PrimitiveType.Cube, "LegBR", table, new Vector3(0.6f, 0.36f, -0.28f), new Vector3(0.06f, 0.72f, 0.06f), wood);

            var lightGo = new GameObject("KeyLight");
            lightGo.transform.SetParent(root, false);
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.95f, 0.88f);
            light.intensity = 1.05f;
            build.KeyLight = light;

            var fillGo = new GameObject("FillLight");
            fillGo.transform.SetParent(root, false);
            fillGo.transform.position = new Vector3(-0.8f, 1.8f, 0.2f);
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.range = 5f;
            fill.intensity = 1.4f;
            fill.color = new Color(1f, 0.82f, 0.7f);
        }

        static async Task BuildBoard(Transform root, StudioBuild build, StudioApp app)
        {
            var board = new GameObject("PedalboardRoot").transform;
            board.SetParent(root, false);
            build.BoardRoot = board;

            var deck = new GameObject("PedalboardMesh").transform;
            deck.SetParent(board, false);
            bool loadedBoard = await ModelLoader.TryInstantiate("PedalboardClean.glb", deck);
            if (!loadedBoard)
            {
                MaterialUtil.Primitive(PrimitiveType.Cube, "BoardFallback", deck, new Vector3(0f, 0.02f, 0f), new Vector3(0.7f, 0.04f, 0.32f),
                    MaterialUtil.ColorMat(new Color(0.18f, 0.19f, 0.22f), 0.7f, 0.35f));
            }

            build.Slots = new Transform[3];
            float[] xs = { 0.2f, 0f, -0.2f };
            for (int i = 0; i < 3; i++)
            {
                var slot = new GameObject("Slot" + (i + 1)).transform;
                slot.SetParent(board, false);
                slot.localPosition = new Vector3(xs[i], 0.045f, 0f);
                var pad = MaterialUtil.Primitive(PrimitiveType.Cube, "Pad", slot, Vector3.zero, new Vector3(0.14f, 0.004f, 0.22f),
                    MaterialUtil.ColorMat(new Color(0.08f, 0.08f, 0.09f)));
                Object.Destroy(pad.GetComponent<Collider>());
                build.Slots[i] = slot;
            }

            var guitar = new GameObject("GuitarInput").transform;
            guitar.SetParent(board, false);
            guitar.localPosition = new Vector3(0.38f, 0.05f, 0f);
            if (!await ModelLoader.TryInstantiate("GuitarInput.glb", guitar))
            {
                MaterialUtil.Primitive(PrimitiveType.Cube, "JackFallback", guitar, Vector3.zero, new Vector3(0.08f, 0.06f, 0.08f),
                    MaterialUtil.ColorMat(new Color(0.1f, 0.1f, 0.12f), 0.6f, 0.4f));
            }
            build.GuitarJack = guitar;

            var amp = new GameObject("Amp").transform;
            amp.SetParent(root, false);
            amp.position = new Vector3(-0.85f, 0f, 0.95f);
            if (!await ModelLoader.TryInstantiate("Amp.glb", amp))
            {
                MaterialUtil.Primitive(PrimitiveType.Cube, "AmpFallback", amp, new Vector3(0f, 0.18f, 0f), new Vector3(0.28f, 0.36f, 0.22f),
                    MaterialUtil.ColorMat(new Color(0.08f, 0.08f, 0.09f), 0.2f, 0.3f));
            }
            var ampJack = new GameObject("AmpJack").transform;
            ampJack.SetParent(amp, false);
            ampJack.localPosition = new Vector3(0.12f, 0.08f, 0f);
            build.AmpJack = ampJack;

            build.Pedals = new PedalActor[3];
            build.Pedals[0] = await BuildPedal(board, app, PedalId.Wah, new Color(0.15f, 0.95f, 1f), new Color(0.06f, 0.12f, 0.15f));
            build.Pedals[1] = await BuildPedal(board, app, PedalId.FuzzWar, new Color(1f, 0.12f, 0.18f), new Color(0.16f, 0.04f, 0.05f));
            build.Pedals[2] = await BuildPedal(board, app, PedalId.MomentaryDelay, new Color(1f, 0.25f, 0.12f), new Color(0.14f, 0.06f, 0.04f));

            var cablesGo = new GameObject("Cables");
            cablesGo.transform.SetParent(board, false);
            var cables = cablesGo.AddComponent<CableView>();
            cables.guitarJack = build.GuitarJack;
            cables.ampJack = build.AmpJack;
            cables.pedals = build.Pedals;
            cables.Build();
            build.Cables = cables;
        }

        static async Task<PedalActor> BuildPedal(Transform board, StudioApp app, PedalId id, Color ledOn, Color ledOff)
        {
            var go = new GameObject(id.ToString());
            go.transform.SetParent(board, false);
            var mesh = new GameObject("Mesh").transform;
            mesh.SetParent(go.transform, false);
            bool loaded = await ModelLoader.TryInstantiate(PedalIds.ModelFile(id), mesh);
            if (!loaded)
            {
                Vector3 size = id == PedalId.Wah ? new Vector3(0.10f, 0.07f, 0.22f) : new Vector3(0.12f, 0.06f, 0.15f);
                Color body = id == PedalId.Wah ? new Color(0.12f, 0.12f, 0.13f) : id == PedalId.FuzzWar ? new Color(0.55f, 0.12f, 0.16f) : new Color(0.18f, 0.2f, 0.22f);
                MaterialUtil.Primitive(PrimitiveType.Cube, "Body", mesh, new Vector3(0f, size.y * 0.5f, 0f), size, MaterialUtil.ColorMat(body, 0.4f, 0.35f));
            }

            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.04f, 0f);
            box.size = id == PedalId.Wah ? new Vector3(0.12f, 0.08f, 0.24f) : new Vector3(0.14f, 0.08f, 0.17f);

            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            var grab = go.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            grab.throwOnDetach = false;
            grab.selectMode = InteractableSelectMode.Single;
            grab.selectEntered.AddListener(_ => app.OnGrabbed(id));
            grab.selectExited.AddListener(_ => app.OnReleased(id));

            var led = MaterialUtil.Primitive(PrimitiveType.Sphere, "LED", go.transform, new Vector3(0f, 0.055f, id == PedalId.Wah ? 0.08f : 0.04f),
                Vector3.one * 0.012f, MaterialUtil.Emissive(ledOn));
            Object.Destroy(led.GetComponent<Collider>());

            Transform treadle = mesh;
            var actor = go.AddComponent<PedalActor>();
            actor.MeshRoot = mesh;
            actor.Treadle = treadle;
            actor.Led = led.GetComponent<Renderer>();
            actor.Grab = grab;
            actor.Setup(id, ledOn, ledOff);
            return actor;
        }

        static void BuildHud(Transform root, StudioBuild build, StudioApp app)
        {
            var canvasGo = new GameObject("StudioHud");
            canvasGo.transform.SetParent(root, false);
            canvasGo.transform.position = new Vector3(0f, 1.35f, 1.55f);
            canvasGo.transform.rotation = Quaternion.Euler(12f, 180f, 0f);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = canvasGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(900f, 420f);
            canvasGo.transform.localScale = Vector3.one * 0.0012f;
            canvasGo.AddComponent<CanvasScaler>();
            canvasGo.AddComponent<GraphicRaycaster>();

            var hud = canvasGo.AddComponent<StudioHud>();
            hud.chainText = MakeText(canvasGo.transform, "Chain", new Vector2(0f, 160f), new Vector2(860f, 48f), 28, TextAnchor.MiddleCenter);
            hud.statusText = MakeText(canvasGo.transform, "Status", new Vector2(0f, 112f), new Vector2(860f, 40f), 20, TextAnchor.MiddleCenter);
            hud.helpText = MakeText(canvasGo.transform, "Help", new Vector2(0f, -175f), new Vector2(860f, 50f), 16, TextAnchor.MiddleCenter);

            hud.playButton = MakeButton(canvasGo.transform, "Play / Pause", new Vector2(-300f, 40f), () => app.TogglePlay());
            hud.liveButton = MakeButton(canvasGo.transform, "Loop / Instrument", new Vector2(-100f, 40f), () => app.ToggleLive());
            hud.inputButton = MakeButton(canvasGo.transform, "Next Input", new Vector2(100f, 40f), () => app.CycleInput());
            hud.gainDownButton = MakeButton(canvasGo.transform, "Gain -", new Vector2(300f, 40f), () => app.NudgeGain(-0.2f));
            hud.gainUpButton = MakeButton(canvasGo.transform, "Gain +", new Vector2(300f, -20f), () => app.NudgeGain(0.2f));
            hud.tableButton = MakeButton(canvasGo.transform, "Board on Table", new Vector2(-300f, -20f), () => app.SetBoardOnTable(true));
            hud.floorButton = MakeButton(canvasGo.transform, "Board on Floor", new Vector2(-100f, -20f), () => app.SetBoardOnTable(false));
            hud.seatedButton = MakeButton(canvasGo.transform, "Seated", new Vector2(100f, -20f), () => app.SetSeated(true));
            hud.roomButton = MakeButton(canvasGo.transform, "Room-scale", new Vector2(-300f, -80f), () => app.SetSeated(false));
            hud.resetButton = MakeButton(canvasGo.transform, "Reset Board", new Vector2(-100f, -80f), () => app.ResetBoard());
            hud.recenterButton = MakeButton(canvasGo.transform, "Recenter", new Vector2(100f, -80f), () => app.Recenter());
            build.Hud = hud;
        }

        static void BuildAudio(Transform root, StudioBuild build)
        {
            var go = new GameObject("GuitarAudio");
            go.transform.SetParent(root, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = 0.85f;
            var dsp = go.AddComponent<GuitarChainDsp>();
            var sfxGo = new GameObject("Sfx");
            sfxGo.transform.SetParent(root, false);
            var sfx = sfxGo.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            sfx.spatialBlend = 0f;
            var director = go.AddComponent<AudioDirector>();
            director.Bind(source, sfx, dsp);
            build.Audio = director;
            build.Dsp = dsp;
        }

        static Text MakeText(Transform parent, string name, Vector2 pos, Vector2 size, int fontSize, TextAnchor anchor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            var text = go.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (text.font == null) text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.fontSize = fontSize;
            text.alignment = anchor;
            text.color = Color.white;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        static Button MakeButton(Transform parent, string label, Vector2 pos, UnityEngine.Events.UnityAction click)
        {
            var go = new GameObject(label);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(180f, 48f);
            rt.anchoredPosition = pos;
            var image = go.AddComponent<Image>();
            image.color = new Color(0.12f, 0.14f, 0.18f, 0.92f);
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(click);
            var text = MakeText(go.transform, "Label", Vector2.zero, new Vector2(170f, 44f), 16, TextAnchor.MiddleCenter);
            text.text = label;
            return button;
        }
    }
}
