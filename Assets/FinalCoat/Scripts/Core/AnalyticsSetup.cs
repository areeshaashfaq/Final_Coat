
using System;
using System.Threading.Tasks;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.UnityConsent;

namespace FinalCoat
{
    public static class AnalyticsSetup
    {
        public static Task InitializationTask { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            InitializationTask = InitializeServices();
        }

        static async Task InitializeServices()
        {
            try
            {
                ConsentState consentState = EndUserConsent.GetConsentState();
                consentState.AnalyticsIntent = ConsentStatus.Granted;

                EndUserConsent.SetConsentState(consentState);

                await UnityServices.InitializeAsync();

                Debug.Log("Analytics initialized successfully");
                Debug.Log("Core state: " + UnityServices.State);

                try
                {
                    var analytics = Unity.Services.Analytics.AnalyticsService.Instance;
                    Debug.Log("Analytics instance is available!");
                }
                catch (Exception e)
                {
                    Debug.LogError("Analytics instance check failed: " + e);
                    throw;
                }
            }
            catch (Exception e)
            {
                Debug.LogError("Analytics initialization failed: " + e);
                throw;
            }
        }
    }
}
