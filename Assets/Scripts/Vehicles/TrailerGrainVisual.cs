using Farm3D.Core;
using Farm3D.Economy;
using UnityEngine;

namespace Farm3D.Vehicles
{
    /// <summary>
    /// Grows a straw-coloured grain block inside the trailer bed as the cargo
    /// hold fills up. The bed is measured from the model mesh: the top ring of
    /// the side walls defines the interior footprint and the floor is the top
    /// of the largest horizontal slab below the walls, so the pile starts on
    /// the bed floor instead of on the chassis underneath it. Subscribing to
    /// the cargo hold keeps loading, selling and save restores in sync.
    /// </summary>
    public sealed class TrailerGrainVisual : MonoBehaviour
    {
        // How far the pile stays inside the measured wall ring, metres.
        private const float WallInset = 0.14f;
        private const float FloorLift = 0.02f;
        private const float TopDrop = 0.10f;

        private Transform _grain;
        private Vector3 _floorCenter;
        private Vector3 _bedSize;
        private CargoHold _cargo;

        public bool IsVisible => _grain != null && _grain.gameObject.activeSelf;

        /// <summary>Bottom of the grain pile in trailer space, metres.</summary>
        public float FloorY => _floorCenter.y;

        /// <summary>Top of the usable bed in trailer space, metres.</summary>
        public float BedTopY => _floorCenter.y + _bedSize.y;

        /// <summary>Centre of the usable bed in trailer space, metres.</summary>
        public Vector3 BedCenter => _floorCenter + new Vector3(0f, _bedSize.y * 0.5f, 0f);

        public static TrailerGrainVisual Attach(TrailerController trailer, GameObject model)
        {
            if (trailer == null || model == null || trailer.Cargo == null)
            {
                return null;
            }

            var visual = trailer.gameObject.AddComponent<TrailerGrainVisual>();
            visual.Build(model, trailer.Cargo);
            return visual;
        }

        private void Build(GameObject model, CargoHold cargo)
        {
            _cargo = cargo;

            // Collect every mesh vertex of the model in trailer space. The
            // low-poly machine models keep their shape in corner vertices, so
            // bands of them describe the bed well enough. The meshes and their
            // matrices are kept for the floor-face pass below.
            var vertices = new System.Collections.Generic.List<Vector3>(512);
            var meshes = new System.Collections.Generic.List<Mesh>(8);
            var matrices = new System.Collections.Generic.List<Matrix4x4>(8);
            foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null)
                {
                    continue;
                }

                meshes.Add(filter.sharedMesh);
                matrices.Add(filter.transform.localToWorldMatrix);
                foreach (Vector3 v in filter.sharedMesh.vertices)
                {
                    vertices.Add(filter.transform.TransformPoint(v));
                }
            }

            foreach (SkinnedMeshRenderer skinned in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (skinned.sharedMesh == null)
                {
                    continue;
                }

                meshes.Add(skinned.sharedMesh);
                matrices.Add(skinned.transform.localToWorldMatrix);
                foreach (Vector3 v in skinned.sharedMesh.vertices)
                {
                    vertices.Add(skinned.transform.TransformPoint(v));
                }
            }

            if (vertices.Count == 0)
            {
                Fail("no mesh vertices");
                return;
            }

            float maxY = float.NegativeInfinity;
            for (int i = 0; i < vertices.Count; i++)
            {
                Vector3 local = transform.InverseTransformPoint(vertices[i]);
                vertices[i] = local;
                maxY = Mathf.Max(maxY, local.y);
            }

            if (maxY < 1f)
            {
                Fail("model too flat (top " + maxY.ToString("0.00") + ")");
                return;
            }

            // Top ring of the side walls: their x/z span is the bed footprint.
            bool found = false;
            Vector3 ringMin = Vector3.zero;
            Vector3 ringMax = Vector3.zero;
            for (int i = 0; i < vertices.Count; i++)
            {
                Vector3 v = vertices[i];
                if (v.y < maxY - 0.12f)
                {
                    continue;
                }

                if (!found)
                {
                    ringMin = v;
                    ringMax = v;
                    found = true;
                }
                else
                {
                    ringMin = Vector3.Min(ringMin, v);
                    ringMax = Vector3.Max(ringMax, v);
                }
            }

            if (!found || ringMax.x - ringMin.x < 0.8f || ringMax.z - ringMin.z < 1f)
            {
                Fail("side wall ring not found");
                return;
            }

            // Bed floor: the top of the largest horizontal slab below the
            // side walls. Trailers have several stacked horizontal faces
            // (chassis top, floor underside, floor top); picking the lowest
            // vertex found the chassis and the grain started under the bed.
            // Sum horizontal face area per 2 cm band and take the highest
            // band that is at least half as large as the biggest one: that
            // is the top of the bed floor, not its underside.
            bool floorFound = false;
            float floor = 0f;
            float bestArea = 0f;
            var areaByBand = new System.Collections.Generic.Dictionary<int, float>(32);
            for (int m = 0; m < meshes.Count; m++)
            {
                Mesh mesh = meshes[m];
                Matrix4x4 matrix = transform.worldToLocalMatrix * matrices[m];
                Vector3[] meshVertices = mesh.vertices;
                int[] triangles = mesh.triangles;
                for (int t = 0; t + 2 < triangles.Length; t += 3)
                {
                    Vector3 a = matrix.MultiplyPoint3x4(meshVertices[triangles[t]]);
                    Vector3 b = matrix.MultiplyPoint3x4(meshVertices[triangles[t + 1]]);
                    Vector3 c = matrix.MultiplyPoint3x4(meshVertices[triangles[t + 2]]);
                    Vector3 cross = Vector3.Cross(b - a, c - a);
                    float area = cross.magnitude * 0.5f;
                    if (area < 0.0001f)
                    {
                        continue;
                    }

                    Vector3 normal = cross / (area * 2f);
                    if (Mathf.Abs(normal.y) < 0.7f)
                    {
                        continue;
                    }

                    Vector3 center = (a + b + c) / 3f;
                    if (center.x < ringMin.x
                        || center.x > ringMax.x
                        || center.z < ringMin.z
                        || center.z > ringMax.z
                        || center.y < maxY * 0.15f
                        || center.y > maxY * 0.70f)
                    {
                        continue;
                    }

                    int band = Mathf.RoundToInt(center.y / 0.02f);
                    areaByBand.TryGetValue(band, out float bandArea);
                    bandArea += area;
                    areaByBand[band] = bandArea;
                    bestArea = Mathf.Max(bestArea, bandArea);
                }
            }

            if (bestArea > 0.01f)
            {
                float threshold = bestArea * 0.5f;
                int bestBand = int.MinValue;
                foreach (System.Collections.Generic.KeyValuePair<int, float> pair in areaByBand)
                {
                    if (pair.Value >= threshold && pair.Key > bestBand)
                    {
                        bestBand = pair.Key;
                    }
                }

                if (bestBand != int.MinValue)
                {
                    floor = bestBand * 0.02f;
                    floorFound = true;
                }
            }

            if (!floorFound)
            {
                // Fallback for models without a readable floor slab: the
                // lowest wall-level geometry between the axle line and the
                // middle of the walls (the drawbar sits outside the ring).
                floor = float.PositiveInfinity;
                for (int i = 0; i < vertices.Count; i++)
                {
                    Vector3 v = vertices[i];
                    if (v.y <= maxY * 0.2f
                        || v.y >= maxY * 0.55f
                        || v.x < ringMin.x
                        || v.x > ringMax.x
                        || v.z < ringMin.z
                        || v.z > ringMax.z)
                    {
                        continue;
                    }

                    floor = Mathf.Min(floor, v.y);
                }

                if (float.IsPositiveInfinity(floor))
                {
                    floor = maxY * 0.3f;
                }
            }

            float bottom = floor + FloorLift;
            float fullTop = maxY - TopDrop;
            _floorCenter = new Vector3(
                (ringMin.x + ringMax.x) * 0.5f,
                bottom,
                (ringMin.z + ringMax.z) * 0.5f);
            _bedSize = new Vector3(
                Mathf.Max(0.5f, (ringMax.x - ringMin.x) - WallInset * 2f),
                Mathf.Max(0.2f, fullTop - bottom),
                Mathf.Max(0.8f, (ringMax.z - ringMin.z) - WallInset * 2f));

            var grain = GameObject.CreatePrimitive(PrimitiveType.Cube);
            grain.name = "Grain Load";
            grain.transform.SetParent(transform, false);
            RuntimeUtility.Destroy(grain.GetComponent<Collider>());
            grain.GetComponent<Renderer>().sharedMaterial = Palette.Straw;
            _grain = grain.transform;

            _cargo.OnChanged += Refresh;
            Refresh();
        }

        private void Fail(string reason)
        {
            Debug.LogWarning("Farm3D: trailer grain visual skipped: " + reason);
            Destroy(this);
        }

        private void Refresh()
        {
            if (_grain == null || _cargo == null)
            {
                return;
            }

            // Any real load gets at least a thin visible layer: a few liters
            // in a 12 000 l trailer would otherwise round to zero height.
            if (_cargo.TotalLiters <= 1f)
            {
                _grain.gameObject.SetActive(false);
                return;
            }

            float fill = _cargo.CapacityL > 0f
                ? Mathf.Clamp01(_cargo.TotalLiters / _cargo.CapacityL)
                : 0f;

            float height = Mathf.Max(0.06f, _bedSize.y * fill);
            _grain.localScale = new Vector3(_bedSize.x, height, _bedSize.z);
            _grain.localPosition = _floorCenter + new Vector3(0f, height * 0.5f, 0f);
            _grain.gameObject.SetActive(true);
        }

        private void OnDestroy()
        {
            if (_cargo != null)
            {
                _cargo.OnChanged -= Refresh;
            }
        }
    }
}
