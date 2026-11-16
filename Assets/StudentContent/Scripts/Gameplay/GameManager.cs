using System;
using System.Collections;
using Items;
using Save;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Gameplay
{
    public class GameManager : MonoBehaviour
    {
        [SerializeField] private InputActionReference pause;

        public int score = 0;
        
        public event Action<int> onScoreChanged;
        public event Action onPause;
        public event Action onResume;
        public event Action onWin;
        public event Action onLoose;

        private void Start()
        {
            SetScore(SaveSystem.LoadScore());
        }

        private void OnEnable()
        {
            pause.action.Enable();
            pause.action.performed += OnPause;
            
            CoinPickup.onAnyCoinPickedUp += IncreaseScore;
        }

        private void OnDisable()
        {
            pause.action.performed -= OnPause;
            pause.action.Disable();
            
            CoinPickup.onAnyCoinPickedUp -= IncreaseScore;
        }

        private void OnDestroy()
        {
            SaveSystem.SaveScore(score);
        }

        private void OnPause(InputAction.CallbackContext context)
        {
            if (Time.timeScale == 0f)
                ResumeGame();
            else
                PauseGame();
        }

        [ContextMenu("Pause Game")]
        private void PauseGame()
        {
            Time.timeScale = 0;
            onPause?.Invoke();
        }
    
        [ContextMenu("Resume Game")]
        private void ResumeGame()
        {
            Time.timeScale = 1;
            onResume?.Invoke();
        }
        
        [ContextMenu("Restart Game")]
        private void RestartGame()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
        
        private void IncreaseScore()
        {
            score++;
            onScoreChanged?.Invoke(score);
        }

        private void SetScore(int newScore)
        {
            score = newScore;
            onScoreChanged?.Invoke(score);
        }
        
        public void LooseGame()
        {
            StartCoroutine(LooseRoutine());
            onLoose?.Invoke();
        }

        public void WinGame()
        {
            StartCoroutine(LooseRoutine());
            onWin?.Invoke();
        }
        
        private IEnumerator LooseRoutine()
        {
            PauseGame();
            yield return new WaitForSecondsRealtime(1f);
            RestartGame();
            ResumeGame();
        }
    }
}