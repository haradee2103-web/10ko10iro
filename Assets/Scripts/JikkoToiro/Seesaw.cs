using System.Collections.Generic;
using UnityEngine;

namespace JikkoToiro
{
    /// <summary>シーソー(この物を支点に X 軸まわりに傾く)。重りが重化すると反対側が持ち上がる。</summary>
    public class Seesaw : MonoBehaviour
    {
        public Paintable weight;
        public float restAngle = 25f;
        public float heavyAngle = -25f;
        public float speed = 30f;
        float angle;

        void Start() => angle = restAngle;

        void Update()
        {
            float target = weight != null && weight.Effective == Gem.Garnet ? heavyAngle : restAngle;
            angle = Mathf.MoveTowards(angle, target, speed * Time.deltaTime);
            transform.localRotation = Quaternion.Euler(angle, 0f, 0f);
        }
    }
}
