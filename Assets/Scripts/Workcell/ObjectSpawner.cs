using UnityEngine;

namespace GoFaCell
{
    /// <summary>Feeds a new cube onto the conveyor at regular intervals while the belt is running.</summary>
    public class ObjectSpawner : MonoBehaviour
    {
        public ConveyorController conveyor;
        public Vector3 spawnPoint;               // world position of the part centre
        public float interval = 6f;
        public int maxOnBelt = 5;
        public float cubeSize = 0.06f;
        public bool Active;                      // driven by the cycle controller (true while the belt runs)

        float timer;
        int counter;
        Material[] mats;

        static readonly Color[] Palette =
        {
            new Color(0.78f, 0.58f, 0.34f), new Color(0.25f, 0.5f, 0.8f), new Color(0.8f, 0.3f, 0.25f), new Color(0.3f, 0.65f, 0.4f)
        };

        void Start()
        {
            mats = new Material[Palette.Length];
            for (int i = 0; i < Palette.Length; i++) mats[i] = MaterialLibrary.Lit(Palette[i], 0f, 0.25f);
            timer = interval * 0.5f;   // first part appears quickly after START
        }

        void Update()
        {
            if (!Active) return;
            timer += Time.deltaTime;
            if (timer < interval) return;
            int onBelt = 0;
            foreach (PartCube c in PartCube.All) if (c.State == PartCube.PartState.OnBelt) onBelt++;
            if (onBelt >= maxOnBelt) return;
            Spawn();
            timer = 0f;
        }

        public void Spawn()
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Part_" + (++counter);
            go.transform.position = spawnPoint + new Vector3(Random.Range(-0.01f, 0.01f), 0.004f, 0f);
            go.transform.localScale = Vector3.one * cubeSize;
            go.GetComponent<Renderer>().sharedMaterial = mats[counter % mats.Length];
            Rigidbody rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.25f;
            rb.constraints = RigidbodyConstraints.FreezeRotation;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            PartCube pc = go.AddComponent<PartCube>();
            pc.Size = cubeSize;
            pc.Body = rb;
            // package tape strip
            GameObject tape = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tape.name = "Tape"; Destroy(tape.GetComponent<Collider>());
            tape.transform.SetParent(go.transform, false);
            tape.transform.localScale = new Vector3(0.18f, 1.01f, 1.01f);
            tape.GetComponent<Renderer>().sharedMaterial = MaterialLibrary.Lit(new Color(0.9f, 0.88f, 0.8f), 0f, 0.4f);
            if (conveyor != null) conveyor.Register(rb);
        }

        public void ResetSpawner() { timer = interval * 0.5f; }
    }
}
