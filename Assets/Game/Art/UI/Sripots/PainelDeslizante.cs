using System.Collections;
using UnityEngine;

public class PainelDeslizante : MonoBehaviour
{
    public RectTransform painel;

    public float distanciaSubida = 1200f;
    public float duracao = 0.4f;

    private Vector2 posicaoAberta;
    private Vector2 posicaoFechada;

    private bool preparado;
    private bool aberto;
    private Coroutine animacao;
    public static bool CatalogoAberto { get; private set; }

    private bool retomarJogoAoFechar;

    void Start()
    {
        Preparar();
    }

    private void Preparar()
    {
        if (preparado || painel == null)
            return;

        // No editor, deixe o painel na posição aberta.
        posicaoAberta = painel.anchoredPosition;

        posicaoFechada = posicaoAberta
            + Vector2.up * Mathf.Max(0f, distanciaSubida);

        painel.anchoredPosition = posicaoFechada;
        painel.gameObject.SetActive(false);

        aberto = false;
        preparado = true;
    }

    public void Alternar()
    {
        if (aberto)
            Fechar();
        else
            Abrir();
    }
    public void Abrir()
    {
        Preparar();

        if (!preparado || aberto)
            return;

        // Guarda se a partida estava rodando antes de abrir.
        if (!CatalogoAberto)
        {
            retomarJogoAoFechar =
                GI.player_card_game != null
                && !GI.player_card_game.game_stopped;
        }

        CatalogoAberto = true;

        if (GI.player_card_game != null)
            GI.player_card_game.pause_game();

        aberto = true;

        if (animacao != null)
            StopCoroutine(animacao);

        painel.gameObject.SetActive(true);
        animacao = StartCoroutine(Animar());
    }

    public void Fechar()
    {
        Preparar();

        if (!preparado || !aberto)
            return;

        aberto = false;

        if (animacao != null)
            StopCoroutine(animacao);

        animacao = StartCoroutine(Animar());
    }
    private IEnumerator Animar()
    {
        Vector2 inicio = painel.anchoredPosition;
        Vector2 destino = aberto ? posicaoAberta : posicaoFechada;

        float tempo = 0f;
        float tempoTotal = Mathf.Max(0.01f, duracao);

        while (tempo < tempoTotal)
        {
            tempo += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(tempo / tempoTotal);
            float suave = Mathf.SmoothStep(0f, 1f, t);

            painel.anchoredPosition =
                Vector2.Lerp(inicio, destino, suave);

            yield return null;
        }

        painel.anchoredPosition = destino;

        if (!aberto)
        {
            painel.gameObject.SetActive(false);

            // Evita que o clique no Back também seja usado na partida.
            yield return null;

            if (retomarJogoAoFechar && GI.player_card_game != null)
                GI.player_card_game.unpause_game();

            retomarJogoAoFechar = false;
            CatalogoAberto = false;
        }

        animacao = null;
    }
}