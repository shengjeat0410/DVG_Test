using UnityEngine;

public enum FootstepSurfaceType
{
    Grass,
    Concrete,
    Wood
}

public class FootstepSurface : MonoBehaviour
{
    public FootstepSurfaceType surfaceType =
        FootstepSurfaceType.Grass;
}