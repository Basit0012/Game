using UnityEngine;

namespace EndlessHallway.Player
{
    public enum SurfaceMaterialType
    {
        Carpet,
        Wood,
        Stone,
        Metal
    }

    /// <summary>
    /// Tags a walkable floor or stair collider with its acoustic surface type for footsteps.
    /// </summary>
    public class FootstepSurface : MonoBehaviour
    {
        [SerializeField] private SurfaceMaterialType surfaceType = SurfaceMaterialType.Carpet;

        public SurfaceMaterialType SurfaceType => surfaceType;

        public void SetSurfaceType(SurfaceMaterialType type)
        {
            surfaceType = type;
        }
    }
}
