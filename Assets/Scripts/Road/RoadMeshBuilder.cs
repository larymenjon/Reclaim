using System.Collections.Generic;
using UnityEngine;

namespace Reclaim.Road
{
    /// <summary>Gera a malha de uma estrada de terra ao longo de uma spline, colada ao terreno.</summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
    public class RoadMeshBuilder : MonoBehaviour
    {
        public List<Vector3> ControlPoints { get; private set; } = new();

        private MeshFilter _filter;
        private MeshRenderer _renderer;
        private MeshCollider _collider;
        private RoadSettings _settings;

        private void Awake()
        {
            _filter = GetComponent<MeshFilter>();
            _renderer = GetComponent<MeshRenderer>();
            _collider = GetComponent<MeshCollider>();
        }

        private void OnEnable()
        {
            RoadResearch.OnPaved += ApplyTier;
        }

        private void OnDisable()
        {
            RoadResearch.OnPaved -= ApplyTier;
        }

        /// <summary>Troca o visual para o nível atual (rastro de terra ou asfalto).</summary>
        private void ApplyTier()
        {
            if (_settings == null || _renderer == null)
            {
                return;
            }

            Material material = _settings.CurrentMaterial;
            if (material == null)
            {
                Debug.LogWarning("[RoadMeshBuilder] Material da estrada não atribuído no RoadSettings.");
                return;
            }

            _renderer.sharedMaterial = material;
            gameObject.name = RoadResearch.IsPaved ? "Estrada_Asfalto" : "Estrada_Terra";
        }

        public void Build(IReadOnlyList<Vector3> controlPoints, RoadSettings settings)
        {
            List<RoadNode> nodes = new List<RoadNode>(controlPoints != null ? controlPoints.Count : 0);
            for (int i = 0; controlPoints != null && i < controlPoints.Count; i++)
            {
                nodes.Add(new RoadNode(controlPoints[i]));
            }

            Build(nodes, settings);
        }

        public void Build(IReadOnlyList<RoadNode> nodes, RoadSettings settings)
        {
            if (nodes == null || nodes.Count < 2)
            {
                Debug.LogError("[RoadMeshBuilder] Precisa de ao menos 2 pontos de controle.");
                return;
            }

            if (settings == null)
            {
                Debug.LogError("[RoadMeshBuilder] RoadSettings e null.");
                return;
            }

            ControlPoints = new List<Vector3>(nodes.Count);
            for (int i = 0; i < nodes.Count; i++)
            {
                ControlPoints.Add(nodes[i].Position);
            }

            _settings = settings;
            ApplyTier();

            var spline = RoadSpline.BuildSpline(nodes, settings.ResolutionPerMeter);
            if (spline.Count < 2)
            {
                Debug.LogError("[RoadMeshBuilder] Spline gerada com menos de 2 pontos.");
                return;
            }

            SnapToTerrain(spline, settings);

            var mesh = BuildMesh(spline, settings);
            if (mesh == null) return;

            _filter.mesh = mesh;
            _collider.sharedMesh = mesh;

        }

        private static void SnapToTerrain(List<Vector3> spline, RoadSettings s)
        {
            for (int i = 0; i < spline.Count; i++)
            {
                Vector3 pt = spline[i];
                Vector3 origin = pt + Vector3.up * s.TerrainSampleHeight;

                if (RoadGroundProbe.TryRaycast(new Ray(origin, Vector3.down), s.TerrainSampleHeight * 2f, s.TerrainLayer, out RaycastHit hit))
                    pt.y = hit.point.y + s.VerticalOffset;
                else
                    pt.y += s.VerticalOffset;

                spline[i] = pt;
            }
        }

        private static Mesh BuildMesh(IReadOnlyList<Vector3> spline, RoadSettings s)
        {
            int n = spline.Count;
            int cross = Mathf.Max(3, s.CrossSectionVerts);
            float halfW = s.RoadWidth * 0.5f;

            var verts = new List<Vector3>(n * cross);
            var norms = new List<Vector3>(n * cross);
            var uvs = new List<Vector2>(n * cross);
            var tris = new List<int>((n - 1) * (cross - 1) * 6);

            float vCoord = 0f;

            for (int i = 0; i < n; i++)
            {
                Vector3 center = spline[i];
                Vector3 tangent = RoadSpline.GetTangent(spline, i);
                tangent.y = 0f;
                if (tangent.sqrMagnitude < 0.001f) tangent = Vector3.forward;
                tangent.Normalize();

                Vector3 right = Vector3.Cross(Vector3.up, tangent).normalized;

                if (i > 0)
                    vCoord += Vector3.Distance(spline[i - 1], spline[i]) / Mathf.Max(0.01f, s.RoadWidth);

                for (int v = 0; v < cross; v++)
                {
                    float t = (float)v / (cross - 1);
                    float xOff = Mathf.Lerp(-halfW, halfW, t);

                    float cosVal = Mathf.Cos((t - 0.5f) * Mathf.PI);
                    float depression = s.CenterDepression * cosVal * cosVal;

                    Vector3 pos = center + right * xOff;
                    pos = ProjectPointToTerrain(pos, s);
                    // O centro afunda em relação às bordas, nunca abaixo do terreno (senão some sob o chão).
                    pos.y += s.CenterDepression - depression;

                    verts.Add(pos);
                    norms.Add(Vector3.up);
                    uvs.Add(new Vector2(t, vCoord));
                }

                if (i > 0)
                {
                    int baseA = (i - 1) * cross;
                    int baseB = i * cross;

                    for (int v = 0; v < cross - 1; v++)
                    {
                        int a0 = baseA + v;
                        int a1 = baseA + v + 1;
                        int b0 = baseB + v;
                        int b1 = baseB + v + 1;
                        tris.Add(a0); tris.Add(b0); tris.Add(a1);
                        tris.Add(a1); tris.Add(b0); tris.Add(b1);
                    }
                }
            }

            if (verts.Count == 0)
            {
                Debug.LogError("[RoadMeshBuilder] Nenhum vertice gerado.");
                return null;
            }

            var mesh = new Mesh { name = "DirtRoad" };
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents(); // o normal map da terra/asfalto precisa de tangentes
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Vector3 ProjectPointToTerrain(Vector3 point, RoadSettings s)
        {
            Vector3 origin = point + Vector3.up * s.TerrainSampleHeight;
            if (RoadGroundProbe.TryRaycast(new Ray(origin, Vector3.down), s.TerrainSampleHeight * 2f, s.TerrainLayer, out RaycastHit hit))
            {
                point.y = hit.point.y + s.VerticalOffset;
            }

            return point;
        }
    }
}
