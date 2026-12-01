using System;
using UnityEngine;

namespace TreasureHunter
{
    /// <summary>
    /// Dicas só quando o jogador precisa delas: cada trecho do jogo (definido pelo objetivo atual) guarda a sua dica,
    /// e ela só aparece depois de <see cref="FailuresForHint"/> erros naquele trecho — levar dano, cair no abismo,
    /// errar a ordem de um puzzle, tentar colocar o totem num lugar inválido, ser visto por um ogro…
    /// Depois de mostrada, a contagem recomeça (mais 3 erros mostram a dica de novo).
    /// </summary>
    public static class HintSystem
    {
        /// <summary>Quantos erros no mesmo trecho até a dica aparecer.</summary>
        public const int FailuresForHint = 3;
        /// <summary>Tempo da dica na tela (segundos).</summary>
        public const float HintDuration = 9f;

        /// <summary>Erros no trecho atual desde a última dica.</summary>
        public static int Failures { get; private set; }
        /// <summary>Dica guardada para o trecho atual (pode ser vazia).</summary>
        public static string CurrentTip { get; private set; } = "";
        /// <summary>Identificador do trecho atual (o texto do objetivo).</summary>
        public static string Context { get; private set; } = "";

        /// <summary>Disparado quando uma dica é mostrada (a UI também reexibe a linha de controles).</summary>
        public static event Action<string> TipShown;

        private static int tipFrame = -1;

        /// <summary>
        /// Zera tudo (início de nível).
        /// </summary>
        public static void ResetForLevel()
        {
            Failures = 0;
            CurrentTip = "";
            Context = "";
            tipFrame = -1;
        }

        /// <summary>
        /// Entrou num trecho novo (objetivo novo): zera a contagem de erros. A dica registrada no mesmo quadro
        /// é mantida (alguns scripts mostram a dica antes de trocar o objetivo).
        /// </summary>
        /// <param name="key">Identificador do trecho.</param>
        public static void EnterContext(string key)
        {
            key = key ?? "";
            if (key == Context) return;
            Context = key;
            Failures = 0;
            if (tipFrame != Time.frameCount) CurrentTip = "";
        }

        /// <summary>
        /// Guarda a dica do trecho atual (ela não aparece agora: só depois de 3 erros).
        /// </summary>
        /// <param name="text">Texto da dica.</param>
        public static void RegisterTip(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            CurrentTip = text;
            tipFrame = Time.frameCount;
        }

        /// <summary>
        /// O jogador errou o que precisava fazer. No terceiro erro do trecho a dica aparece.
        /// </summary>
        public static void Fail()
        {
            Failures++;
            if (Failures < FailuresForHint) return;
            Failures = 0;
            ShowNow();
        }

        /// <summary>
        /// Mostra a dica do trecho agora (e a linha de controles).
        /// </summary>
        public static void ShowNow()
        {
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.ui != null && !string.IsNullOrEmpty(CurrentTip)) gm.ui.ShowTipNow("Dica: " + CurrentTip, HintDuration);
            TipShown?.Invoke(CurrentTip);
        }
    }
}
