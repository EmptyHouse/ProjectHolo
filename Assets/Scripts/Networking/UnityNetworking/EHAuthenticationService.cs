using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine;


#if UNITY_EDITOR
using ParrelSync;
#endif

public static class EHAuthenticationService 
{
    public static string PlayerId { get; private set; }

    public static async Task Login()
    {
        if (UnityServices.State == ServicesInitializationState.Uninitialized)
        {
            InitializationOptions Options = new InitializationOptions();
            #if UNITY_EDITOR
            string Profile = ClonesManager.IsClone() ? ClonesManager.GetArgument() : "Primary";
            Debug.Log(Profile + " - Signed In");
            Options.SetProfile(Profile);
            #endif

            await UnityServices.InitializeAsync(Options);
        }

        if (!AuthenticationService.Instance.IsSignedIn)
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
            PlayerId = AuthenticationService.Instance.PlayerId;
        }
    }

    public static void Logout()
    {
        if (IsSignedIn())
        {
            AuthenticationService.Instance.SignOut();
        }

        if (NetworkManager.Singleton)
        {
            GameObject.Destroy(NetworkManager.Singleton.gameObject);
        }
    }

    public static bool IsSignedIn() => UnityServices.State == ServicesInitializationState.Initialized && AuthenticationService.Instance.IsSignedIn;
}
