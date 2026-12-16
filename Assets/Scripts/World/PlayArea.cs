using UnityEngine;

namespace ZooWorld
{
    public class PlayArea
    {
        // Snake is the long one. Keep the whole body inside the camera, not just the pivot.
        const float Margin = 1.05f;
        const float MinHalfWidth = 1.5f;
        const float MinDepth = 3f;
        const float SideJitter = 0.4f;
        const float CenterSlack = 0.2f;
        const float FallbackHalf = 6f;

        readonly Camera camera;

        int builtFrame = -1;
        Rect rect;

        public PlayArea(Camera camera)
        {
            this.camera = camera;
        }

        public Vector3 RandomPoint()
        {
            var area = Current();
            return new Vector3(
                Random.Range(area.xMin, area.xMax),
                0f,
                Random.Range(area.yMin, area.yMax));
        }

        public Vector3 Clamp(Vector3 position)
        {
            var area = Current();
            position.x = Mathf.Clamp(position.x, area.xMin, area.xMax);
            position.y = 0f;
            position.z = Mathf.Clamp(position.z, area.yMin, area.yMax);
            return position;
        }

        public float DistanceInside(Vector3 position, Vector3 direction)
        {
            var area = Current();
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f)
                return 0f;

            direction.Normalize();
            float limit = float.PositiveInfinity;

            if (direction.x > 0.0001f)
                limit = Mathf.Min(limit, (area.xMax - position.x) / direction.x);
            else if (direction.x < -0.0001f)
                limit = Mathf.Min(limit, (area.xMin - position.x) / direction.x);

            if (direction.z > 0.0001f)
                limit = Mathf.Min(limit, (area.yMax - position.z) / direction.z);
            else if (direction.z < -0.0001f)
                limit = Mathf.Min(limit, (area.yMin - position.z) / direction.z);

            if (float.IsInfinity(limit))
                return 0f;

            return Mathf.Max(0f, limit);
        }

        public Vector3 Inward(Vector3 position)
        {
            var area = Current();
            var center = new Vector3(area.center.x, 0f, area.center.y);
            var toCenter = center - new Vector3(position.x, 0f, position.z);
            if (toCenter.sqrMagnitude < CenterSlack * CenterSlack)
                return RandomDirection();

            var dir = toCenter.normalized;
            var side = new Vector3(-dir.z, 0f, dir.x);
            dir = (dir + side * Random.Range(-SideJitter, SideJitter)).normalized;
            dir.y = 0f;
            return dir;
        }

        public static Vector3 RandomDirection()
        {
            var dir = Random.insideUnitSphere;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f)
                dir = Vector3.forward;
            return dir.normalized;
        }

        Rect Current()
        {
            if (builtFrame == Time.frameCount)
                return rect;

            builtFrame = Time.frameCount;
            rect = Build();
            return rect;
        }

        Rect Build()
        {
            var plane = new Plane(Vector3.up, Vector3.zero);
            var hits = new Vector3[4];
            var corners = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f)
            };

            for (int i = 0; i < 4; i++)
            {
                var ray = camera.ViewportPointToRay(new Vector3(corners[i].x, corners[i].y, 0f));
                if (!plane.Raycast(ray, out float distance))
                {
                    Debug.LogError("Camera does not see the ground, play area fell back to a default box");
                    return new Rect(-FallbackHalf, -FallbackHalf, FallbackHalf * 2f, FallbackHalf * 2f);
                }

                hits[i] = ray.GetPoint(distance);
            }

            // Tilted top-down view hits the ground as a trapezoid. Use the narrow end
            // so the rectangle stays on screen instead of poking out of the corners.
            float nearWidth = Mathf.Abs(hits[1].x - hits[0].x);
            float farWidth = Mathf.Abs(hits[3].x - hits[2].x);
            float halfWidth = Mathf.Min(nearWidth, farWidth) * 0.5f - Margin;
            if (halfWidth < MinHalfWidth)
                halfWidth = MinHalfWidth;

            float zMin = Mathf.Min(hits[0].z, hits[1].z, hits[2].z, hits[3].z) + Margin;
            float zMax = Mathf.Max(hits[0].z, hits[1].z, hits[2].z, hits[3].z) - Margin;
            if (zMax < zMin + MinDepth)
            {
                float mid = (zMin + zMax) * 0.5f;
                float halfDepth = MinDepth * 0.5f;
                zMin = mid - halfDepth;
                zMax = mid + halfDepth;
            }

            float centerX = (hits[0].x + hits[1].x + hits[2].x + hits[3].x) * 0.25f;
            return Rect.MinMaxRect(centerX - halfWidth, zMin, centerX + halfWidth, zMax);
        }
    }
}
