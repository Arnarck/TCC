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
        Preparar();

        if (!preparado)
        {
            Debug.LogWarning(
                "Arraste o painel para o campo Painel.",
                this
            );
            return;
        }

        aberto = !aberto;

        if (animacao != null)
            StopCoroutine(animacao);

        painel.gameObject.SetActive(true);
        animacao = StartCoroutine(Animar());
    }
    public void Abrir()
    {
        Preparar();

        if (!preparado || aberto)
            return;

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
            painel.gameObject.SetActive(false);

        animacao = null;
    }
}