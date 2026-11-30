using UnityEngine;
using StarterAssets;

[RequireComponent(typeof(FirstPersonController))]
public class WaterMovementSlowdown : MonoBehaviour
{
    [Header("Посилання на воду")]
    [SerializeField] private Transform waterPlane; // Перетягни сюди FloodWater

    [Header("Пороги глибини (в метрах від ніг гравця)")]
    [SerializeField] private float ankleDepth = 0.15f;
    [SerializeField] private float kneeDepth = 0.5f;
    [SerializeField] private float waistDepth = 1.0f;

    [Header("Відсоток сповільнення (%)")]
    [Range(0f, 90f)] [SerializeField] private float kneeSlowdownPercent = 20f;
    [Range(0f, 90f)] [SerializeField] private float waistSlowdownPercent = 40f;
    [Range(0f, 90f)] [SerializeField] private float deepSlowdownPercent = 60f;

    [Header("Плавність зміни швидкості")]
    [SerializeField] private float transitionSpeed = 5f;

    private FirstPersonController _controller;
    private float _baseMoveSpeed;
    private float _baseSprintSpeed;
    private float _currentSlowdownPercent;

    private void Start()
    {
        _controller = GetComponent<FirstPersonController>();
        _baseMoveSpeed = _controller.MoveSpeed;
        _baseSprintSpeed = _controller.SprintSpeed;
    }

    private void Update()
    {
        if (waterPlane == null || _controller == null) return;

        // Якщо вода вимкнена (наприклад, після переходу в нову кімнату) — миттєво повертаємо нормальну швидкість
        if (!waterPlane.gameObject.activeInHierarchy)
        {
            if (_currentSlowdownPercent > 0f)
            {
                _currentSlowdownPercent = 0f;
                _controller.MoveSpeed = _baseMoveSpeed;
                _controller.SprintSpeed = _baseSprintSpeed;
            }
            return;
        }

        // Глибина води відносно ніг гравця
        float depth = waterPlane.position.y - transform.position.y;
        float targetSlowdown = GetSlowdownPercent(depth);

        // Плавний перехід між відсотками
        _currentSlowdownPercent = Mathf.MoveTowards(
            _currentSlowdownPercent,
            targetSlowdown,
            transitionSpeed * 20f * Time.deltaTime
        );

        // Віднімаємо відсоток від базової швидкості
        float speedMultiplier = 1f - (_currentSlowdownPercent / 100f);
        _controller.MoveSpeed = _baseMoveSpeed * speedMultiplier;
        _controller.SprintSpeed = _baseSprintSpeed * speedMultiplier;
    }

    private float GetSlowdownPercent(float depth)
    {
        if (depth < ankleDepth) return 0f;
        if (depth < kneeDepth) return kneeSlowdownPercent;
        if (depth < waistDepth) return waistSlowdownPercent;
        return deepSlowdownPercent;
    }
}