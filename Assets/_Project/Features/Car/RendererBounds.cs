using UnityEngine;

public static class RendererBounds
{
    public static Bounds InSpace(Transform space, Renderer renderer)
    {
        Bounds local = renderer.localBounds;
        Bounds result = new Bounds(ToSpace(space, renderer.transform, local.center), Vector3.zero);

        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f);
            result.Encapsulate(ToSpace(space, renderer.transform, local.center + Vector3.Scale(local.extents, corner)));
        }

        return result;
    }

    private static Vector3 ToSpace(Transform space, Transform source, Vector3 point) =>
        space.InverseTransformPoint(source.TransformPoint(point));
}
