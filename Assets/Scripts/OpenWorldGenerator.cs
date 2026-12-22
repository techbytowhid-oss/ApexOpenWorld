using UnityEngine;

namespace ApexOpenWorld
{
    public class OpenWorldGenerator : MonoBehaviour
    {
        public float worldSize = 1200f;
        public float blockSize = 90f;
        public float roadWidth = 14f;
        public int gridHalfCount = 4;

        private Shader litShader;
        private Material asphaltMat;
        private Material laneMat;
        private Material groundMat;
        private Material curbMat;
        private Material trunkMat;
        private Material foliageMat;
        private Material lampPoleMat;
        private Material lampGlowMat;
        private Material[] buildingMats;

        private void Awake()
        {
            litShader = Resources.Load<Shader>("NeonLit") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            InitMaterials();
            BuildGround();
            BuildRoadGrid();
            BuildCityBlocks();
            BuildMountainRing();
            SetupAtmosphere();
        }

        private void InitMaterials()
        {
            asphaltMat = CreateMat(new Color(0.14f, 0.145f, 0.155f), 0.05f, 0.25f);
            laneMat = CreateMat(new Color(0.95f, 0.85f, 0.22f), 0.02f, 0.35f);
            groundMat = CreateMat(new Color(0.19f, 0.27f, 0.16f), 0.02f, 0.12f);
            curbMat = CreateMat(new Color(0.55f, 0.56f, 0.58f), 0.05f, 0.25f);
            trunkMat = CreateMat(new Color(0.32f, 0.22f, 0.14f), 0.0f, 0.1f);
            foliageMat = CreateMat(new Color(0.14f, 0.36f, 0.15f), 0.0f, 0.18f);
            lampPoleMat = CreateMat(new Color(0.28f, 0.3f, 0.32f), 0.75f, 0.6f);
            lampGlowMat = CreateMat(new Color(1f, 0.94f, 0.78f), 0.0f, 0.9f);

            buildingMats = new[]
            {
                CreateMat(new Color(0.46f, 0.49f, 0.54f), 0.25f, 0.45f),
                CreateMat(new Color(0.24f, 0.31f, 0.38f), 0.65f, 0.82f),
                CreateMat(new Color(0.58f, 0.54f, 0.49f), 0.1f, 0.28f),
                CreateMat(new Color(0.33f, 0.36f, 0.42f), 0.5f, 0.7f),
                CreateMat(new Color(0.62f, 0.64f, 0.66f), 0.2f, 0.4f)
            };
        }

        private void BuildGround()
        {
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "WorldGround";
            ground.transform.SetParent(transform, false);
            ground.transform.position = new Vector3(0f, -0.5f, 0f);
            ground.transform.localScale = new Vector3(worldSize, 1f, worldSize);
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;
        }

        private void BuildRoadGrid()
        {
            Transform roadRoot = new GameObject("RoadNetwork").transform;
            roadRoot.SetParent(transform, false);

            float totalLen = (gridHalfCount * 2 + 1) * blockSize;

            for (int i = -gridHalfCount; i <= gridHalfCount; i++)
            {
                float offset = i * blockSize;

                // North-South road
                CreateStrip($"Road_NS_{i}", roadRoot, new Vector3(offset, 0.02f, 0f), new Vector3(roadWidth, 0.04f, totalLen), asphaltMat);
                CreateStrip($"Lane_NS_{i}", roadRoot, new Vector3(offset, 0.05f, 0f), new Vector3(0.35f, 0.02f, totalLen), laneMat);

                // East-West road
                CreateStrip($"Road_EW_{i}", roadRoot, new Vector3(0f, 0.025f, offset), new Vector3(totalLen, 0.04f, roadWidth), asphaltMat);
                CreateStrip($"Lane_EW_{i}", roadRoot, new Vector3(0f, 0.055f, offset), new Vector3(totalLen, 0.02f, 0.35f), laneMat);
            }
        }

        private void BuildCityBlocks()
        {
            Transform cityRoot = new GameObject("CityBlocks").transform;
            cityRoot.SetParent(transform, false);

            Random.InitState(42);
            float usable = blockSize - roadWidth - 10f;

            for (int gx = -gridHalfCount; gx < gridHalfCount; gx++)
            {
                for (int gz = -gridHalfCount; gz < gridHalfCount; gz++)
                {
                    Vector3 center = new Vector3((gx + 0.5f) * blockSize, 0f, (gz + 0.5f) * blockSize);

                    // Sidewalk pad
                    GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    pad.name = $"BlockPad_{gx}_{gz}";
                    pad.transform.SetParent(cityRoot, false);
                    pad.transform.position = center + new Vector3(0f, 0.08f, 0f);
                    pad.transform.localScale = new Vector3(usable + 6f, 0.16f, usable + 6f);
                    pad.GetComponent<Renderer>().sharedMaterial = curbMat;

                    // Keep one central park block open near spawn
                    if (gx == 0 && gz == 0)
                    {
                        for (int t = 0; t < 12; t++)
                        {
                            float tx = center.x + Random.Range(-usable * 0.42f, usable * 0.42f);
                            float tz = center.z + Random.Range(-usable * 0.42f, usable * 0.42f);
                            SpawnTree(cityRoot, new Vector3(tx, 0.16f, tz));
                        }
                        continue;
                    }

                    // 2-4 buildings per block
                    int count = Random.Range(2, 5);
                    for (int b = 0; b < count; b++)
                    {
                        float w = Random.Range(14f, 24f);
                        float d = Random.Range(14f, 24f);
                        float h = Random.Range(14f, 68f);

                        Vector3 bPos = center + new Vector3(
                            Random.Range(-usable * 0.3f, usable * 0.3f),
                            h * 0.5f + 0.16f,
                            Random.Range(-usable * 0.3f, usable * 0.3f)
                        );

                        GameObject bld = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        bld.name = $"Building_{gx}_{gz}_{b}";
                        bld.transform.SetParent(cityRoot, false);
                        bld.transform.position = bPos;
                        bld.transform.localScale = new Vector3(w, h, d);
                        bld.GetComponent<Renderer>().sharedMaterial = buildingMats[Random.Range(0, buildingMats.Length)];
                    }

                    // Corner streetlight
                    SpawnStreetLight(cityRoot, center + new Vector3(usable * 0.48f, 0.16f, usable * 0.48f));
                }
            }
        }

        private void BuildMountainRing()
        {
            Transform mtnRoot = new GameObject("MountainRing").transform;
            mtnRoot.SetParent(transform, false);
            Material mtnMat = CreateMat(new Color(0.24f, 0.28f, 0.26f), 0.0f, 0.08f);

            int peaks = 24;
            float radius = worldSize * 0.47f;
            for (int i = 0; i < peaks; i++)
            {
                float angle = (i / (float)peaks) * Mathf.PI * 2f;
                float height = Random.Range(65f, 155f);
                float width = Random.Range(110f, 180f);

                GameObject mtn = GameObject.CreatePrimitive(PrimitiveType.Cube);
                mtn.name = $"Mountain_{i}";
                mtn.transform.SetParent(mtnRoot, false);
                mtn.transform.position = new Vector3(Mathf.Cos(angle) * radius, height * 0.4f, Mathf.Sin(angle) * radius);
                mtn.transform.rotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f);
                mtn.transform.localScale = new Vector3(width, height, width * 0.65f);
                mtn.GetComponent<Renderer>().sharedMaterial = mtnMat;
            }
        }

        private void SpawnTree(Transform parent, Vector3 basePos)
        {
            GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.transform.SetParent(parent, false);
            trunk.transform.position = basePos + Vector3.up * 2.1f;
            trunk.transform.localScale = new Vector3(0.45f, 2.1f, 0.45f);
            trunk.GetComponent<Renderer>().sharedMaterial = trunkMat;

            GameObject crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            crown.transform.SetParent(parent, false);
            crown.transform.position = basePos + Vector3.up * 5.2f;
            crown.transform.localScale = new Vector3(3.4f, 3.8f, 3.4f);
            Destroy(crown.GetComponent<Collider>());
            crown.GetComponent<Renderer>().sharedMaterial = foliageMat;
        }

        private void SpawnStreetLight(Transform parent, Vector3 basePos)
        {
            GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.transform.SetParent(parent, false);
            pole.transform.position = basePos + Vector3.up * 4.2f;
            pole.transform.localScale = new Vector3(0.22f, 4.2f, 0.22f);
            pole.GetComponent<Renderer>().sharedMaterial = lampPoleMat;

            GameObject bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bulb.transform.SetParent(parent, false);
            bulb.transform.position = basePos + Vector3.up * 8.4f;
            bulb.transform.localScale = new Vector3(0.75f, 0.5f, 0.75f);
            Destroy(bulb.GetComponent<Collider>());
            bulb.GetComponent<Renderer>().sharedMaterial = lampGlowMat;
        }

        private void SetupAtmosphere()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0022f;
            RenderSettings.fogColor = new Color(0.68f, 0.78f, 0.9f);
        }

        private static void CreateStrip(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            strip.name = name;
            strip.transform.SetParent(parent, false);
            strip.transform.position = pos;
            strip.transform.localScale = scale;
            strip.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private Material CreateMat(Color color, float metallic, float smoothness)
        {
            Material m = new Material(litShader) { color = color };
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            return m;
        }
    }
}