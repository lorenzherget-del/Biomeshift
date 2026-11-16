using UnityEngine;

public class PlayerShooter : MonoBehaviour
{
    [Header("Shooting Setup")]
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private Transform firePoint;
    [SerializeField] private float fireCooldown = 0.5f;

    private float nextFireTime = 0f;

    private void Update()
    {
        
        if (Time.timeScale == 0f || (GameManager.Instance != null && GameManager.Instance.IsPaused))
        {
            return;
        }

        bool isAiming = Input.GetMouseButton(1);

        if (isAiming && Input.GetMouseButtonDown(0) && Time.time >= nextFireTime)
        {
            Shoot();
            nextFireTime = Time.time + fireCooldown;
        }
    }

    private void Shoot()
    {
        if (bulletPrefab == null || firePoint == null) return;

        Instantiate(bulletPrefab, firePoint.position, firePoint.rotation);
    }
}