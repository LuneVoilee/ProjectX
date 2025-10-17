#region

using UnityEngine;

#endregion

namespace World.Map
{
    /// <summary>
    /// 鱼群目标点，用于 Cinemachine 跟随
    /// 该物体会始终跟随鱼群的中心位置
    /// </summary>
    public class BoidsTarget : MonoBehaviour
    {
        [Header("设置")]
        public BoidsManager boidsManager;
        public bool smoothFollow = true;
        public float smoothSpeed = 10f;

        private Vector3 m_Velocity;

        private void LateUpdate()
        {
            if (boidsManager == null)
                return;

            var targetPosition = boidsManager.GetBoidsCenter();

            if (smoothFollow)
            {
                transform.position = Vector3.SmoothDamp(
                    transform.position,
                    targetPosition,
                    ref m_Velocity,
                    1f / smoothSpeed
                );
            }
            else
            {
                transform.position = targetPosition;
            }
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, 2f);
        }
    }
}
