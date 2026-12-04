using UnityEngine;
using UnityEngine.UI;

namespace Learn2Talk.Communication
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PowerWordOverlay : MaskableGraphic
    {
        [SerializeField] private Transform focusSurface;
        private Renderer source;
        private Transform player;
        private Camera view;
        private float elapsed, duration;
        private bool watching;
        private float watchingDarkness, revealStartDarkness;
        public bool IsPlaying => enabled && (watching || duration > 0);
        public float Darkness => watching ? watchingDarkness : duration > 0 ?
            Mathf.Lerp(revealStartDarkness, 1, Mathf.Clamp01(elapsed / .3f)) * Mathf.Clamp01((duration - elapsed) / .9f) : 0;
        public void BeginWatching(Renderer television, Transform recipient, Camera camera)
        {
            source = television; player = recipient; view = camera;
            watching = true; watchingDarkness = 0; duration = 0; elapsed = 0;
            raycastTarget = false; enabled = true; SetVerticesDirty();
        }
        public void SetWatchingProgress(float progress)
        {
            if (!watching) return;
            watchingDarkness = Mathf.SmoothStep(0, 1, Mathf.Clamp01(progress));
            SetVerticesDirty();
        }
        public void Play(Renderer television, Transform recipient, Camera camera, float seconds)
        {
            source = television; player = recipient; view = camera;
            revealStartDarkness = watching ? watchingDarkness : 0;
            watching = false;
            duration = Mathf.Max(.5f, seconds); elapsed = 0;
            raycastTarget = false; enabled = true; SetVerticesDirty();
        }
        public void Stop() { watching = false; watchingDarkness = revealStartDarkness = 0; duration = 0; enabled = false; }
        private void Update()
        {
            if (Time.timeScale <= 0) return;
            if (source == null || player == null || view == null || !watching && (elapsed += Time.unscaledDeltaTime) >= duration) { Stop(); return; }
            SetVerticesDirty();
        }
        private Vector2 Local(Vector3 world)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, view.WorldToScreenPoint(world), null, out var point);
            return point;
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (source == null || player == null || view == null || !IsPlaying || view.WorldToScreenPoint(source.bounds.center).z <= 0) return;
            Bounds bounds = source.bounds;
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = bounds.center + Vector3.Scale(bounds.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                var point = Local(corner); min = Vector2.Min(min, point); max = Vector2.Max(max, point);
            }
            Rect rect = rectTransform.rect;
            Rect hole = Rect.MinMaxRect(min.x - 6, min.y - 6, max.x + 6, max.y + 6);
            if (!rect.Overlaps(hole)) return;
            float envelope = Mathf.Clamp01(elapsed / .3f) * Mathf.Clamp01((duration - elapsed) / .9f);
            Color dim = new Color(0, 0, 0, .94f * Darkness);
            float left = Mathf.Clamp(hole.xMin, rect.xMin, rect.xMax), right = Mathf.Clamp(hole.xMax, rect.xMin, rect.xMax);
            float bottom = Mathf.Clamp(hole.yMin, rect.yMin, rect.yMax), top = Mathf.Clamp(hole.yMax, rect.yMin, rect.yMax);
            if (focusSurface != null)
            {
                Vector2 a = Local(focusSurface.TransformPoint(new Vector3(-.5f, -.5f, 0))), b = Local(focusSurface.TransformPoint(new Vector3(-.5f, .5f, 0)));
                Vector2 c = Local(focusSurface.TransformPoint(new Vector3(.5f, .5f, 0))), d = Local(focusSurface.TransformPoint(new Vector3(.5f, -.5f, 0)));
                Vector2 bl = a.x < d.x ? a : d, br = a.x < d.x ? d : a;
                Vector2 tl = b.x < c.x ? b : c, tr = b.x < c.x ? c : b;
                bl = Vector2.Max(rect.min, Vector2.Min(rect.max, bl)); br = Vector2.Max(rect.min, Vector2.Min(rect.max, br));
                tl = Vector2.Max(rect.min, Vector2.Min(rect.max, tl)); tr = Vector2.Max(rect.min, Vector2.Min(rect.max, tr));
                Vector2 outerTL = new Vector2(rect.xMin, rect.yMax), outerBR = new Vector2(rect.xMax, rect.yMin);
                Polygon(mesh, rect.min, outerTL, tl, bl, dim); Polygon(mesh, outerTL, rect.max, tr, tl, dim);
                Polygon(mesh, rect.max, outerBR, br, tr, dim); Polygon(mesh, outerBR, rect.min, bl, br, dim);
            }
            else
            {
                Quad(mesh, new Vector2(rect.xMin, rect.yMin), new Vector2(rect.xMax, bottom), dim);
                Quad(mesh, new Vector2(rect.xMin, top), new Vector2(rect.xMax, rect.yMax), dim);
                Quad(mesh, new Vector2(rect.xMin, bottom), new Vector2(left, top), dim);
                Quad(mesh, new Vector2(right, bottom), new Vector2(rect.xMax, top), dim);
            }
            if (watching) return;
            Vector2 start = Local(source.bounds.center), end = Local(player.position + Vector3.up * .5f);
            Vector2 delta = end - start, perpendicular = new Vector2(-delta.y, delta.x).normalized;
            for (int i = 0; i < 28; i++)
            {
                float t = Mathf.Repeat(elapsed * .65f + i / 28f, 1);
                Vector2 bend = perpendicular * Mathf.Sin(i * 2.4f) * (35 + i);
                Vector2 p = Path(start, end, bend, t), tail = Path(start, end, bend, Mathf.Max(0, t - .09f));
                Vector2 normal = new Vector2(-(p - tail).y, (p - tail).x).normalized * 1.8f;
                Color glow = new Color(.65f + .3f * (i % 2), .87f, 1, envelope * Mathf.Sin(t * Mathf.PI));
                int index = mesh.currentVertCount;
                mesh.AddVert(tail - normal, glow, Vector2.zero); mesh.AddVert(tail + normal, glow, Vector2.zero);
                mesh.AddVert(p + normal, glow, Vector2.zero); mesh.AddVert(p - normal, glow, Vector2.zero);
                mesh.AddTriangle(index, index + 1, index + 2); mesh.AddTriangle(index, index + 2, index + 3);
                Quad(mesh, p - Vector2.one * 2.4f, p + Vector2.one * 2.4f, glow);
            }
        }
        private static Vector2 Path(Vector2 start, Vector2 end, Vector2 bend, float t) => Vector2.Lerp(start, end, t) + bend * Mathf.Sin(t * Mathf.PI);
        private static void Polygon(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color tint)
        {
            int i = mesh.currentVertCount;
            mesh.AddVert(a, tint, Vector2.zero); mesh.AddVert(b, tint, Vector2.zero);
            mesh.AddVert(c, tint, Vector2.zero); mesh.AddVert(d, tint, Vector2.zero);
            mesh.AddTriangle(i, i + 1, i + 2); mesh.AddTriangle(i, i + 2, i + 3);
        }
        private static void Quad(VertexHelper mesh, Vector2 min, Vector2 max, Color tint)
        {
            if (max.x <= min.x || max.y <= min.y) return;
            int i = mesh.currentVertCount;
            mesh.AddVert(min, tint, Vector2.zero); mesh.AddVert(new Vector2(min.x, max.y), tint, Vector2.zero);
            mesh.AddVert(max, tint, Vector2.zero); mesh.AddVert(new Vector2(max.x, min.y), tint, Vector2.zero);
            mesh.AddTriangle(i, i + 1, i + 2); mesh.AddTriangle(i, i + 2, i + 3);
        }
    }
}
