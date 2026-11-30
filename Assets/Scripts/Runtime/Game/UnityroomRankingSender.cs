using System.Collections.Generic;
using SymphonyFrameWork.System.ServiceLocate;
using UnityEngine;
using unityroom.Api;

namespace Taurus.Runtime.Game
{
    /// <summary>
    ///     リザルト確定時にクリア Wave 数を unityroom の公式スコアボードへ送信するフック。
    ///     WebGL 実機でのみ送信し、エディタや PC ビルドでは安全にスキップする。
    /// </summary>
    public class UnityroomRankingSender : MonoBehaviour
    {
        [SerializeField] private GameController _gameController;

        [Header("unityroom スコアボード設定")]
        [SerializeField, Min(1)] private int _boardNo = 1;
        [SerializeField] private ScoreboardWriteMode _writeMode = ScoreboardWriteMode.HighScoreDesc;
        [SerializeField] private bool _sendZeroScore;
        [SerializeField] private bool _sendOnRetire;
        [SerializeField] private bool _webGlOnly = true;

        private GameController _subscribedController;
        private bool _isRetiring;

        private void OnEnable()
        {
            ResolveAndBindGameController();
        }

        private void OnDisable()
        {
            UnbindGameController();
        }

        private void ResolveAndBindGameController()
        {
            if (ServiceLocator.TryGetInstance<GameController>(out GameController located))
            {
                BindGameController(located);
                return;
            }

            if (_gameController != null)
            {
                BindGameController(_gameController);
            }

            ServiceLocator.RegisterAfterLocate<GameController>(HandleGameControllerLocated);
        }

        private void HandleGameControllerLocated(GameController controller)
        {
            if (this == null || !isActiveAndEnabled)
            {
                return;
            }

            BindGameController(controller);
        }

        private void BindGameController(GameController controller)
        {
            if (controller == null || ReferenceEquals(_subscribedController, controller))
            {
                return;
            }

            UnbindGameController();
            _subscribedController = controller;
            _gameController = controller;
            _subscribedController.OnRunRetired += HandleRunRetired;
            _subscribedController.OnGameFinished += HandleGameFinished;
        }

        private void UnbindGameController()
        {
            if (_subscribedController == null)
            {
                return;
            }

            _subscribedController.OnRunRetired -= HandleRunRetired;
            _subscribedController.OnGameFinished -= HandleGameFinished;
            _subscribedController = null;
        }

        private void HandleRunRetired()
        {
            _isRetiring = true;
        }

        private void HandleGameFinished(int clearedWaves, int expectedCount, int playerCount, IReadOnlyList<int> records)
        {
            bool retired = _isRetiring;
            _isRetiring = false;

            if (retired && !_sendOnRetire)
            {
                return;
            }

            if (clearedWaves <= 0 && !_sendZeroScore)
            {
                return;
            }

            if (_webGlOnly && !IsWebGlRuntime())
            {
                return;
            }

            IUnityroomApiClient client = UnityroomApiClient.Instance;
            if (client == null)
            {
                Debug.LogWarning($"[{nameof(UnityroomRankingSender)}] UnityroomApiClient がシーンに無いためスコア送信をスキップしました。", this);
                return;
            }

            client.SendScore(_boardNo, clearedWaves, _writeMode);
        }

        private static bool IsWebGlRuntime()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return true;
#else
            return false;
#endif
        }
    }
}
