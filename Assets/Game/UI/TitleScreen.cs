using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class TitleScreen : MonoBehaviour
{
    [Header("Painéis")]
    public GameObject painelTitle;
    public GameObject painelMenu;
    public GameObject painelAnimation;
    public GameObject painelAnimationQuitMenu;

    [Header("Fade Principal (Image)")]
    public Image telaFade;
    public float duracaoFade = 0.6f;

    [Header("Fade Secundário (Intro)")]
    public GameObject objetoFadeStart;
    public Image blackScreenBGintro;
    public float duracaoFadeInObjeto = 0.6f;  // Tempo para o objeto aparecer (0 -> 1)
    public float tempoEsperaObjeto = 2f;      // Tempo parado na opacidade máxima (1)
    public float duracaoFadeOutObjeto = 0.6f; // Tempo para os dois sumirem juntos (1 -> 0)

    private CanvasGroup canvasGroupObjeto;
    private CanvasGroup blackScreenBGIntroCanvas;
    private bool emTransicao;

    void Awake()
    {
        if (objetoFadeStart != null)
        {
            canvasGroupObjeto = objetoFadeStart.GetComponent<CanvasGroup>();
            if (canvasGroupObjeto == null)
            {
                canvasGroupObjeto = objetoFadeStart.AddComponent<CanvasGroup>();
            }
        }

        // Garante que o blackScreenBGintro tenha um CanvasGroup de forma segura
        if (blackScreenBGintro != null)
        {
            blackScreenBGIntroCanvas = blackScreenBGintro.GetComponent<CanvasGroup>();
            if (blackScreenBGIntroCanvas == null)
            {
               // blackScreenBGIntroCanvas = blackScreenBGintro.AddComponent<CanvasGroup>();
            }
        }
    }

    IEnumerator Start()
    {
        emTransicao = true;

        painelTitle.SetActive(true);
        painelMenu.SetActive(false);

        if (objetoFadeStart != null)
        {
            StartCoroutine(FazerFadeGameObject());
        }

        yield return FazerFade(1f, 0f);

        emTransicao = false;
    }

    void Update()
    {
        if (!emTransicao && Input.anyKeyDown)
        {
            StartCoroutine(AbrirMenu());
        }
    }

    IEnumerator AbrirMenu()
    {
        emTransicao = true;

        yield return FazerFade(0f, 1f);

        painelMenu.SetActive(true);
        painelAnimation.SetActive(true);
        painelAnimationQuitMenu.SetActive(true);
        painelTitle.SetActive(false);

        yield return null;

        yield return FazerFade(1f, 0f);
    }

    IEnumerator FazerFade(float inicio, float fim)
    {
        float tempo = 0f;
        float duracao = Mathf.Max(0.01f, duracaoFade);

        Color cor = Color.black;
        cor.a = inicio;
        telaFade.color = cor;

        while (tempo < duracao)
        {
            tempo += Time.unscaledDeltaTime;

            cor.a = Mathf.Lerp(inicio, fim, tempo / duracao);
            telaFade.color = cor;

            yield return null;
        }

        cor.a = fim;
        telaFade.color = cor;
    }

    IEnumerator FazerFadeGameObject()
    {
        // Ativa o objeto começando invisível (0)
        objetoFadeStart.SetActive(true);
        canvasGroupObjeto.alpha = 0f;

        // Ativa o fundo preto já com opacidade máxima (1)
        if (blackScreenBGintro != null)
        {
            blackScreenBGintro.gameObject.SetActive(true);
            blackScreenBGIntroCanvas.alpha = 1f;
        }

        // 1. FADE IN (0 -> 1 apenas no objetoFadeStart)
        float tempoIn = 0f;
        float duracaoIn = Mathf.Max(0.01f, duracaoFadeInObjeto);

        while (tempoIn < duracaoIn)
        {
            tempoIn += Time.unscaledDeltaTime;
            canvasGroupObjeto.alpha = Mathf.Lerp(0f, 1f, tempoIn / duracaoIn);
            yield return null;
        }

        canvasGroupObjeto.alpha = 1f;

        // 2. TEMPO DE ESPERA NA OPACIDADE MÁXIMA
        yield return new WaitForSecondsRealtime(tempoEsperaObjeto);

        // 3. FADE OUT (1 -> 0 nos dois juntos)
        float tempoOut = 0f;
        float duracaoOut = Mathf.Max(0.01f, duracaoFadeOutObjeto);

        while (tempoOut < duracaoOut)
        {
            tempoOut += Time.unscaledDeltaTime;
            float alphaAtual = Mathf.Lerp(1f, 0f, tempoOut / duracaoOut);
            
            canvasGroupObjeto.alpha = alphaAtual;
            
            if (blackScreenBGintro != null)
            {
                blackScreenBGIntroCanvas.alpha = alphaAtual;
            }

            yield return null;
        }

        // Finaliza e desativa os dois objetos
        canvasGroupObjeto.alpha = 0f;
        objetoFadeStart.SetActive(false);

        if (blackScreenBGintro != null)
        {
            blackScreenBGIntroCanvas.alpha = 0f;
            blackScreenBGintro.gameObject.SetActive(false);
        }
    }
}
