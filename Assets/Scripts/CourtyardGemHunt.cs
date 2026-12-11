using System.Collections.Generic;
using UnityEngine;
using TMPro;

[DisallowMultipleComponent]
[DefaultExecutionOrder(-10)]
public sealed class CourtyardGemHunt : MonoBehaviour
{
    [Header("Courtyard")]
    [SerializeField] private GameObject gemModel;
    [SerializeField] private Collider courtyardGround;
    [SerializeField] private Transform player;
    [SerializeField] private Camera playerView;
    [SerializeField] private Vector2 courtyardCenter = new Vector2(0f, -11f);
    [SerializeField] private Vector2 courtyardSize = new Vector2(15f, 18f);
    [SerializeField, Min(1)] private int gemCount = 15;
    [SerializeField, Min(0.1f)] private float gemSize = 0.23f;
    [SerializeField, Min(0.1f)] private float pickupRange = 2f;

    [Header("Torchlight Shine")]
    [SerializeField] private FlashlightToggle torch;
    [SerializeField] private Sprite shineSprite;
    [SerializeField, Min(0.1f)] private float shineRange = 12f;
    [SerializeField, Range(1f, 60f)] private float shineHalfAngle = 16f;

    [Header("Feedback")]
    [SerializeField] private DialoguePresenter dialogue;
    [SerializeField, TextArea] private string firstGemDialogue = "Mom might like this. I hope she won't be mad anymore.";
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip gemChime;
    [SerializeField] private AudioClip torchClick;
    [SerializeField] private Vector3 promptOffset = new Vector3(0f, 0.23f, 0f);

    private sealed class Gem
    {
        public GameObject Object;
        public SpriteRenderer Shine;
        public float Phase;
        public float ShineSize;
        public Renderer Model;
    }

    private readonly List<Gem> gems = new List<Gem>();
    private Light torchLight;
    private bool previousTorchState;
    private Gem pickupTarget;
    private int collected;
    public int CollectedCount => collected;
    public int TotalCount => gemCount;
    [SerializeField] private TMP_Text gemCounterText;
    public TMP_Text GemCounterText => gemCounterText;

    private EndingCutsceneTrigger openingDoor;
    private bool CanCollect => openingDoor == null || openingDoor.OpeningDoorDialogueFinished;

    private void Start()
    {
        openingDoor = FindFirstObjectByType<EndingCutsceneTrigger>();
        UpdateGemCounter();
        if (torch != null)
            torchLight = torch.GetComponent<Light>();

        if (gemModel == null || courtyardGround == null || playerView == null || player == null)
        {
            Debug.LogError("Courtyard gems need a model, ground, player, and player camera.", this);
            return;
        }

        MeshFilter[] variants = gemModel.GetComponentsInChildren<MeshFilter>();
        if (variants.Length == 0)
        {
            Debug.LogError("The gemstone model has no imported meshes.", this);
            return;
        }

        List<Vector3> positions = FindSpawnPositions();
        if (positions.Count < gemCount)
        {
            Debug.LogError($"Only {positions.Count} safe courtyard gem positions found. Expand the courtyard area.", this);
            return;
        }

        for (int i = 0; i < gemCount; i++)
        {
            int selected = Random.Range(i, positions.Count);
            Vector3 position = positions[selected];
            positions[selected] = positions[i];
            positions[i] = position;
            SpawnGem(variants[Random.Range(0, variants.Length)], position, i + 1);
        }
        Debug.Log($"Spawned {gems.Count} courtyard gems.", this);
    }

    private List<Vector3> FindSpawnPositions()
    {
        // Use the component's rectangle to constrain the search to this house's yard.
        // Flood-fill from the player so spots behind fences or inside the house are excluded.
        const float spacing = 0.65f;
        int columns = Mathf.CeilToInt(courtyardSize.x / spacing);
        int rows = Mathf.CeilToInt(courtyardSize.y / spacing);
        Vector2 minimum = courtyardCenter - courtyardSize * 0.5f;
        var floor = new Dictionary<Vector2Int, Vector3>();
        for (int x = 0; x < columns; x++)
        for (int z = 0; z < rows; z++)
        {
            var origin = new Vector3(minimum.x + x * spacing, player.position.y + 2.5f, minimum.y + z * spacing);
            if (!courtyardGround.Raycast(new Ray(origin, Vector3.down), out RaycastHit ground, 5f))
                continue;

            Vector3 foot = ground.point;
            if (Physics.CheckCapsule(foot + Vector3.up * 0.24f, foot + Vector3.up * 1.45f, 0.18f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                continue;
            floor.Add(new Vector2Int(x, z), foot);
        }

        var seed = new Vector2Int();
        float nearest = float.PositiveInfinity;
        foreach (var tile in floor)
        {
            float distance = (tile.Value - player.position).sqrMagnitude;
            if (distance < nearest)
            {
                nearest = distance;
                seed = tile.Key;
            }
        }
        var candidates = new List<Vector3>();
        if (floor.Count == 0)
            return candidates;

        var visited = new HashSet<Vector2Int> { seed };
        var frontier = new Queue<Vector2Int>();
        frontier.Enqueue(seed);
        Vector2Int[] directions = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
        while (frontier.Count > 0)
        {
            Vector2Int cell = frontier.Dequeue();
            Vector3 foot = floor[cell];
            if (cell.x % 2 == 0 && cell.y % 2 == 0)
                candidates.Add(foot);

            foreach (Vector2Int direction in directions)
            {
                Vector2Int adjacent = cell + direction;
                if (visited.Contains(adjacent) || !floor.TryGetValue(adjacent, out Vector3 next))
                    continue;
                if (Physics.Linecast(foot + Vector3.up * 0.45f, next + Vector3.up * 0.45f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    continue;
                visited.Add(adjacent);
                frontier.Enqueue(adjacent);
            }
        }
        return candidates;
    }

    private void SpawnGem(MeshFilter variant, Vector3 ground, int number)
    {
        Mesh mesh = variant.sharedMesh;
        Bounds bounds = mesh.bounds;
        float size = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
        float scale = gemSize / Mathf.Max(size, 0.0001f);
        var gem = new GameObject($"Gem {number:00}");
        gem.transform.SetParent(transform, true);
        gem.transform.SetPositionAndRotation(ground, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
        var model = new GameObject("Gem model", typeof(MeshFilter), typeof(MeshRenderer));
        model.transform.SetParent(gem.transform, false);
        model.transform.localScale = Vector3.one * scale;
        model.transform.localPosition = new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z) * scale + Vector3.up * 0.045f;
        model.GetComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = model.GetComponent<MeshRenderer>();
        renderer.sharedMaterials = variant.GetComponent<MeshRenderer>().sharedMaterials;
        var gloss = new MaterialPropertyBlock();
        gloss.SetFloat("roughnessFactor", 0.18f);
        gloss.SetFloat("_Smoothness", 0.82f);
        renderer.SetPropertyBlock(gloss);

        var sparkle = new GameObject("Torchlight shine", typeof(SpriteRenderer));
        sparkle.transform.SetParent(gem.transform, false);
        sparkle.transform.position = renderer.bounds.center;
        SpriteRenderer sprite = sparkle.GetComponent<SpriteRenderer>();
        sprite.sprite = shineSprite;
        sprite.enabled = false;
        gems.Add(new Gem
        {
            Object = gem,
            Shine = sprite,
            Model = renderer,
            Phase = Random.Range(0f, 2f * Mathf.PI),
            ShineSize = gemSize * Random.Range(0.55f, 1.15f) / Mathf.Max(shineSprite == null ? 1f : shineSprite.bounds.size.x, 0.001f)
        });
    }

    private void LateUpdate()
    {
        bool torchOn = torchLight != null && torchLight.isActiveAndEnabled && torch.HasFlashlight;
        if (torch != null && torch.HasFlashlight && Input.GetKeyDown(KeyCode.L) && torchOn != previousTorchState &&
            sfxSource != null && torchClick != null)
            sfxSource.PlayOneShot(torchClick);
        previousTorchState = torchOn;

        if (playerView == null || player == null || Time.timeScale == 0f)
        {
            pickupTarget = null;
            return;
        }

        pickupTarget = null;
        float bestDistance = pickupRange * pickupRange;
        Vector3 eyes = playerView.transform.position;
        float cone = Mathf.Cos(shineHalfAngle * Mathf.Deg2Rad);
        foreach (Gem gem in gems)
        {
            Vector3 center = gem.Model.bounds.center;
            if (torchOn)
            {
                Vector3 beam = center - torchLight.transform.position;
                gem.Shine.enabled = beam.sqrMagnitude <= shineRange * shineRange &&
                    Vector3.Dot(torchLight.transform.forward, beam.normalized) >= cone &&
                    !Physics.Linecast(torchLight.transform.position, center, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                if (gem.Shine.enabled)
                {
                    float pulse = 0.72f + 0.28f * Mathf.Sin(Time.time * 5f + gem.Phase);
                    // Move toward the camera along the same sightline to keep the glint
                    // centered on the gem while drawing in front of its facets.
                    Bounds bounds = gem.Model.bounds;
                    Ray sightline = new Ray(eyes, center - eyes);
                    if (bounds.IntersectRay(sightline, out float surfaceDistance))
                        gem.Shine.transform.position = sightline.GetPoint(Mathf.Max(0f, surfaceDistance - 0.003f));
                    gem.Shine.transform.rotation = playerView.transform.rotation;
                    gem.Shine.transform.localScale = Vector3.one * (gem.ShineSize * (0.82f + pulse * 0.18f));
                    gem.Shine.color = new Color(0.86f, 0.98f, 1f, pulse);
                }
            }
            else
            {
                gem.Shine.enabled = false;
            }

            Vector3 toGem = center - eyes;
            float distance = (center - player.position).sqrMagnitude;
            if (distance < bestDistance && Vector3.Dot(playerView.transform.forward, toGem.normalized) >= 0.88f &&
                !Physics.Linecast(eyes, center, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                bestDistance = distance;
                pickupTarget = gem;
            }
        }
    }

    public bool TryGetPickupPrompt(out Vector3 position)
    {
        position = default;
        if (!CanCollect || pickupTarget == null || !isActiveAndEnabled || Time.timeScale == 0f)
            return false;
        position = pickupTarget.Object.transform.position + promptOffset + Vector3.up * gemSize;
        return true;
    }

    public void CollectTarget()
    {
        if (!CanCollect || pickupTarget == null)
            return;

        Gem gem = pickupTarget;
        pickupTarget = null;
        gems.Remove(gem);
        Destroy(gem.Object);
        collected++;
        UpdateGemCounter();
        Debug.Log($"{collected} out of {gemCount} gem collected", this);
        if (sfxSource != null && gemChime != null)
            sfxSource.PlayOneShot(gemChime);
        if (collected == 1 && dialogue != null)
            dialogue.Show(firstGemDialogue);
    }

    private void UpdateGemCounter()
    {
        if (gemCounterText != null)
            gemCounterText.text = $"{collected} / {gemCount}";
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(new Vector3(courtyardCenter.x, 0.25f, courtyardCenter.y),
            new Vector3(courtyardSize.x, 0.5f, courtyardSize.y));
    }
}

#if UNITY_EDITOR
internal static class CourtyardGemSetup
{
    private const string ModelPath = "Assets/Objects/Gem/low_poly_stylized_gemstones.glb";
    private const string ChimePath = "Assets/Sound/Sound Effect/Gem Pickup Chime.wav";
    private const string ShinePath = "Assets/Objects/Gem/Gem Shine.png";

    [UnityEditor.MenuItem("Tools/Courtyard Gems/Install Unity glTFast")]
    private static void InstallImporter()
    {
        UnityEditor.PackageManager.Client.Add("com.unity.cloud.gltfast");
    }

    [UnityEditor.MenuItem("Tools/Courtyard Gems/Wire CompleteLevel")]
    private static void Wire()
    {
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "CompleteLevel")
            return;

        var model = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        var player = Object.FindFirstObjectByType<PlayerMovement>();
        var ground = GameObject.Find("Object/Floor")?.GetComponent<Collider>();
        var torch = Object.FindFirstObjectByType<FlashlightToggle>();
        var dialogue = Object.FindFirstObjectByType<DialoguePresenter>();
        var trigger = Object.FindFirstObjectByType<EndingCutsceneTrigger>();
        var source = GameObject.Find("SFXManager")?.GetComponent<AudioSource>();
        if (model == null || player == null || ground == null || torch == null || trigger == null || source == null)
        {
            Debug.LogError($"Gem setup missing model={model}, player={player}, ground={ground}, torch={torch}, trigger={trigger}, SFX={source}");
            return;
        }

        MakeShine();
        MakeChime();
        var hunt = Object.FindFirstObjectByType<CourtyardGemHunt>();
        if (hunt == null)
            hunt = UnityEditor.Undo.AddComponent<CourtyardGemHunt>(new GameObject("Courtyard Gem Hunt"));
        var fields = new UnityEditor.SerializedObject(hunt);
        fields.FindProperty("gemModel").objectReferenceValue = model;
        fields.FindProperty("courtyardGround").objectReferenceValue = ground;
        fields.FindProperty("player").objectReferenceValue = player.transform;
        fields.FindProperty("playerView").objectReferenceValue = torch.playerCamera;
        fields.FindProperty("torch").objectReferenceValue = torch;
        fields.FindProperty("dialogue").objectReferenceValue = dialogue;
        fields.FindProperty("sfxSource").objectReferenceValue = source;
        fields.FindProperty("gemChime").objectReferenceValue = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(ChimePath);
        fields.FindProperty("torchClick").objectReferenceValue = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sound/Sound Effect/Button Sound 1.mp3");
        fields.FindProperty("shineSprite").objectReferenceValue = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(ShinePath);
        fields.ApplyModifiedProperties();
        var ending = new UnityEditor.SerializedObject(trigger);
        ending.FindProperty("gemHunt").objectReferenceValue = hunt;
        ending.ApplyModifiedProperties();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(hunt.gameObject.scene);
        UnityEditor.Selection.activeGameObject = hunt.gameObject;
    }

    private static void MakeShine()
    {
        if (System.IO.File.Exists(ShinePath))
            return;
        var texture = new Texture2D(128, 128, TextureFormat.RGBA32, false);
        for (int y = 0; y < 128; y++)
        for (int x = 0; x < 128; x++)
        {
            Vector2 p = new Vector2(x - 63.5f, y - 63.5f) / 64f;
            float ray = Mathf.Exp(-Mathf.Min(Mathf.Abs(p.x), Mathf.Abs(p.y)) * 47f) *
                Mathf.Pow(Mathf.Clamp01(1f - Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y))), 2.6f);
            float halo = 0.33f * Mathf.Exp(-p.sqrMagnitude * 18f);
            texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(ray + halo)));
        }
        texture.Apply();
        System.IO.File.WriteAllBytes(ShinePath, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        UnityEditor.AssetDatabase.ImportAsset(ShinePath);
        var importer = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(ShinePath);
        importer.textureType = UnityEditor.TextureImporterType.Sprite;
        importer.spriteImportMode = UnityEditor.SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();
    }

    private static void MakeChime()
    {
        if (System.IO.File.Exists(ChimePath))
            return;
        const int sampleRate = 44100;
        const int samples = sampleRate * 7 / 10;
        using (var writer = new System.IO.BinaryWriter(System.IO.File.Create(ChimePath)))
        {
            writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + samples * 2);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(sampleRate);
            writer.Write(sampleRate * 2);
            writer.Write((short)2);
            writer.Write((short)16);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            writer.Write(samples * 2);
            float[] notes = { 1046.50f, 1567.98f, 2093.0f };
            for (int sample = 0; sample < samples; sample++)
            {
                float time = sample / (float)sampleRate;
                float sampleValue = 0f;
                for (int note = 0; note < notes.Length; note++)
                {
                    float t = time - note * 0.047f;
                    if (t < 0f) continue;
                    float phase = 2f * Mathf.PI * notes[note] * t;
                    float envelope = Mathf.Min(1f, t * 650f) * Mathf.Exp(-t * 7f) * Mathf.Clamp01((0.7f - time) * 16f);
                    sampleValue += (Mathf.Sin(phase) + 0.28f * Mathf.Sin(phase * 2.37f)) * envelope * 0.17f;
                }
                writer.Write((short)(short.MaxValue * Mathf.Clamp(sampleValue, -1f, 1f)));
            }
        }
        UnityEditor.AssetDatabase.ImportAsset(ChimePath);
    }
}
#endif
