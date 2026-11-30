using System.Collections.Generic;
using UnityEngine;

namespace JikkoToiro
{
    /// <summary>
    /// 条件がそろうと開く扉(ふだんは床に沈む。openOffset で開く向きを変えられる＝下りてくる橋など)。
    /// activators は全部 ON、inverted は全部 OFF の時に開く。
    /// </summary>
    public class Door : MonoBehaviour
    {
        public List<MonoBehaviour> activators = new List<MonoBehaviour>();
        [Tooltip("これが ON の間は閉まる(逆スイッチ・電気が通ると閉まる扉)")]
        public List<MonoBehaviour> inverted = new List<MonoBehaviour>();
        [Tooltip("条件が外れても、この秒数は開いたまま")]
        public float holdTime;
        [Tooltip("一度開いたら開きっぱなし")]
        public bool latch;
        [Tooltip("開いた時の移動量(親から見たローカル)。0 なら自分の高さぶん床に沈む")]
        public Vector3 openOffset;
        public float speed = 5f;
        [Tooltip("activators のどれか1つが ON なら開く(オフ = 全部 ON が必要)")]
        public bool any;

        Vector3 closedLocal;
        float height;
        float lastOpen = -100f;
        bool latched;

        void Start()
        {
            closedLocal = transform.localPosition;
            height = transform.lossyScale.y;
        }

        /// <summary>条件そのもの(開いたままの時間は含めない)。</summary>
        public bool Condition
        {
            get
            {
                if (activators.Count == 0 && inverted.Count == 0) return false;
                bool anyOn = false;
                foreach (var a in activators)
                {
                    bool on = a is IActivator ia0 && ia0.IsActive;
                    if (on) anyOn = true;
                    else if (!any) return false;
                }
                if (any && activators.Count > 0 && !anyOn) return false;
                foreach (var a in inverted)
                    if (a is IActivator ia && ia.IsActive) return false;
                return true;
            }
        }

        public bool IsOpen => latched || Time.time - lastOpen <= holdTime;

        bool wasOpen;

        void Update()
        {
            if (Condition)
            {
                lastOpen = Time.time;
                if (latch) latched = true;
            }
            bool open = IsOpen;
            if (open && !wasOpen) Juice.DoorOpened(transform.position, transform.lossyScale);
            wasOpen = open;
            Vector3 offset = openOffset != Vector3.zero ? openOffset : Vector3.down * (height + 0.05f);
            Vector3 target = open ? closedLocal + offset : closedLocal;
            transform.localPosition = Vector3.MoveTowards(transform.localPosition, target, speed * Time.deltaTime);
        }
    }
}
