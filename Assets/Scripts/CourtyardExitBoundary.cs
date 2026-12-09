using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(CharacterController))]
public sealed class CourtyardExitBoundary : MonoBehaviour
{
    [SerializeField] private Transform courtyardHouse;
    [SerializeField] private EndingCutsceneTrigger paperQuest;
    [SerializeField] private DialoguePresenter dialogue;
    [SerializeField] private string[] blockedExitLines =
    {
        "Not yet. I still need to find my paper.",
        "Mom could be back any minute. Where did I leave that paper?",
        "I can't leave without my test paper. Mom might find it first!"
    };

    [SerializeField] private BoxCollider[] playableAreaWalls = System.Array.Empty<BoxCollider>();
    [SerializeField] private string[] outerBoundaryLines =
    {
        "No time to wander. Mom could be home any minute!",
        "A midnight stroll sounds fun. Getting grounded doesn't.",
        "The street can wait. I've got a paper to deal with."
    };

    private int nextOuterLine;
    private Collider lastBoundaryHit;
    private readonly List<BoxCollider> barriers = new List<BoxCollider>();
    private float lastPushAt = float.NegativeInfinity;
    private bool spokeOnThisAttempt;
    private int nextLine;

    private void Awake()
    {
        if (courtyardHouse == null || paperQuest == null)
            return;

        Renderer[] fencePieces = courtyardHouse.GetComponentsInChildren<Renderer>();
        AddGate(fencePieces, "Box092", "Box095");
        AddGate(fencePieces, "Box089", "Box090");
    }

    private void AddGate(Renderer[] fencePieces, string firstName, string secondName)
    {
        Renderer first = System.Array.Find(fencePieces, piece => piece.name == firstName);
        Renderer second = System.Array.Find(fencePieces, piece => piece.name == secondName);
        if (first == null || second == null)
        {
            Debug.LogWarning($"Courtyard exit fence pieces {firstName} and {secondName} were not found.", this);
            return;
        }

        Bounds left = first.bounds;
        Bounds right = second.bounds;
        if (left.center.x > right.center.x)
            (left, right) = (right, left);

        float gap = right.min.x - left.max.x;
        if (gap <= 0f)
            return;

        var gate = new GameObject($"Courtyard Exit Barrier ({firstName})");
        float bottom = Mathf.Min(left.min.y, right.min.y) - 0.3f;
        float top = Mathf.Max(left.max.y, right.max.y) + 1f;
        gate.transform.position = new Vector3(
            (left.max.x + right.min.x) * 0.5f,
            (bottom + top) * 0.5f,
            (left.center.z + right.center.z) * 0.5f);
        BoxCollider wall = gate.AddComponent<BoxCollider>();
        wall.size = new Vector3(gap + 0.5f, top - bottom, 0.55f);
        barriers.Add(wall);
    }

    private void Update()
    {
        if (barriers.Count == 0 || paperQuest == null || !paperQuest.HasPickedUpPaper)
            return;

        ClearGates();

    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (!isActiveAndEnabled || Mathf.Abs(Vector3.Dot(hit.moveDirection, hit.normal)) < 0.1f)
            return;

        var box = hit.collider as BoxCollider;
        bool outerWall = box != null && System.Array.IndexOf(playableAreaWalls, box) >= 0;
        bool lockedGate = box != null && paperQuest != null && !paperQuest.HasPickedUpPaper && barriers.Contains(box);
        if (!outerWall && !lockedGate)
            return;

        if (Time.time - lastPushAt > 0.25f || lastBoundaryHit != box)
            spokeOnThisAttempt = false;
        lastPushAt = Time.time;
        lastBoundaryHit = box;

        string[] lines = outerWall ? outerBoundaryLines : blockedExitLines;
        if (spokeOnThisAttempt || dialogue == null || dialogue.HasActiveLine || lines.Length == 0)
            return;

        int index = outerWall ? nextOuterLine : nextLine;
        dialogue.Show(lines[index]);
        if (outerWall)
            nextOuterLine = (index + 1) % lines.Length;
        else
            nextLine = (index + 1) % lines.Length;
        spokeOnThisAttempt = true;
    }

    private void OnDestroy()
    {
        ClearGates();
    }

    private void ClearGates()
    {
        foreach (BoxCollider barrier in barriers)
        {
            if (barrier != null)
            {
                barrier.enabled = false;
                Destroy(barrier.gameObject);
            }
        }
        barriers.Clear();
    }
}
