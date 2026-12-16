namespace FpsHorrorKit
{
    using UnityEngine;
    using UnityEngine.UI;

    public class FlashLightUpdater : MonoBehaviour
    {
        [SerializeField] private Item itemFlashLight;
        [SerializeField] private Image flashLightBatteryImage;
        [SerializeField] private float batteryDecraseSpeed = .25f;
        [Header("Level 4 Torch Blackouts")]
        [SerializeField] private float blackoutIntervalMin = 4f;
        [SerializeField] private float blackoutIntervalMax = 8f;
        [SerializeField] private float blackoutDurationMin = 1f;
        [SerializeField] private float blackoutDurationMax = 2.5f;

        private float nextBlackoutTime;
        private float blackoutEndTime;
        private bool blackoutActive;


        private void Start()
        {
            flashLightBatteryImage.fillAmount = itemFlashLight.energyLevel / 100f;
            ScheduleNextBlackout();
            if (itemFlashLight.energyLevel > 0)
            {
                itemFlashLight.isEnergyEnough = true;
            }
        }
        public void UpdateBattery(float energyLevel)
        {
            itemFlashLight.energyLevel += energyLevel;
            flashLightBatteryImage.fillAmount = itemFlashLight.energyLevel / 100f;

            if (itemFlashLight.energyLevel > 100)
            {
                itemFlashLight.energyLevel = 100;
            }
        }
        private void LateUpdate()
        {
            if (itemFlashLight == null || ItemUsageSystem.Instance == null || ItemUsageSystem.Instance._light == null)
                return;

            bool levelFourTorchInUse = GameFlow.CurrentLevel == 4 && itemFlashLight.isUsingItem;
            if (!levelFourTorchInUse)
            {
                blackoutActive = false;
                ScheduleNextBlackout();
            }
            else
            {
                if (blackoutActive && Time.time >= blackoutEndTime)
                {
                    blackoutActive = false;
                    ScheduleNextBlackout();
                }
                else if (!blackoutActive && Time.time >= nextBlackoutTime)
                {
                    blackoutActive = true;
                    blackoutEndTime = Time.time + Random.Range(blackoutDurationMin, blackoutDurationMax);
                }
            }

            if (itemFlashLight.isUsingItem && itemFlashLight.energyLevel > 0)
            {
                itemFlashLight.energyLevel -= Time.deltaTime * batteryDecraseSpeed;
                if (flashLightBatteryImage != null) flashLightBatteryImage.fillAmount = itemFlashLight.energyLevel / 100f;
                itemFlashLight.isEnergyEnough = true;
            }
            else if (itemFlashLight.energyLevel <= 0)
            {
                itemFlashLight.isEnergyEnough = false;
            }

            bool lightOn = itemFlashLight.isUsingItem && itemFlashLight.isEnergyEnough && !blackoutActive;
            ItemUsageSystem.Instance._light.SetActive(lightOn);
        }

        private void ScheduleNextBlackout()
        {
            nextBlackoutTime = Time.time + Random.Range(blackoutIntervalMin, blackoutIntervalMax);
        }
    }
}
