using UnityEngine;
namespace Toto.Runtime
{
    public sealed class GameBootstrap : MonoBehaviour
    {
        private void Start()
        {
            var session = GameSession.EnsureExists();
            session.LoadMainMenu();
        }
    }
}
