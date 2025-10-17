#region

using UnityEngine;

#endregion

namespace World.Map
{
    public class Boid : MonoBehaviour
    {
        [HideInInspector] public Vector3 Velocity;

        private void Update()
        {
            transform.position += Velocity * Time.deltaTime;
        }
    }
}