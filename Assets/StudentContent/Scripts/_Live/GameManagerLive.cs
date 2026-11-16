using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace _Live
{
    public class GameManagerLive : MonoBehaviour
    {
        public InputActionReference pause;

        private void OnEnable()
        {
            pause.action.Enable();
            pause.action.performed += HandlePauseButtonPressed;
        }

        private void OnDisable()
        {
            pause.action.performed -= HandlePauseButtonPressed;
            pause.action.Disable();
        }

        private void PauseGame()
        {
            Time.timeScale = 0;
        }

        private void ResumeGame()
        {
            Time.timeScale = 1;
        }

        private void RestartGame()
        {
            
        }
        
        private void HandlePauseButtonPressed(InputAction.CallbackContext obj)
        {
            if (Time.timeScale == 0f)
                ResumeGame();
            else
                PauseGame();
        }
    }
}