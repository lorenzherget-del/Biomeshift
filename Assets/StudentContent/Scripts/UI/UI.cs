using Gameplay;
using TMPro;
using UnityEngine;

namespace UI
{
    public class UI : MonoBehaviour
    {
        public GameManager gameManager;
        public TMP_Text scoreText;
        public TMP_Text infoText;

        private void Awake()
        {
            infoText.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
           gameManager.onScoreChanged += SetScoreText;
           gameManager.onPause += HandleGamePaused;
           gameManager.onResume += HandleGameResumed;
           gameManager.onLoose += HandleGameLost;
           gameManager.onWin += HandleGameWon;
        }

        private void OnDisable()
        {
            gameManager.onScoreChanged -= SetScoreText;
            gameManager.onPause -= HandleGamePaused;
            gameManager.onResume -= HandleGameResumed;
        }
        
        private void HandleGamePaused()
        {
            SetInfoText("Game Paused");
            infoText.gameObject.SetActive(true);
        }
        
        private void HandleGameResumed()
        {
            infoText.gameObject.SetActive(false);
        }

        private void HandleGameLost()
        {
            SetInfoText("Game Lost");
            infoText.gameObject.SetActive(true);
        }

        private void HandleGameWon()
        {
            SetInfoText("Game Won");
            infoText.gameObject.SetActive(true);
        }
        
        private void SetScoreText(int score)
        {
            scoreText.text = score.ToString();
        }
        
        private void SetInfoText(string info)
        {
            infoText.text = info;
        }
    }
}