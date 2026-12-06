using System.Collections;
using UnityEngine;

public class AnimacaoCreditos : MonoBehaviour
{
    [Header("OBJETOS")]
    public GameObject grupoAnimado;
    public GameObject conteudoCreditos;

    [Tooltip("Objetos originais que somem ao abrir os créditos.")]
    public GameObject[] esconderDuranteCreditos;

    [Header("PARTES: 0 FUNDO, 1 FOLHA, 2 FRENTE")]
    public RectTransform[] partesAnimadas;
    public RectTransform[] destinoAlinhado;
    public RectTransform[] destinoFolhaPuxada;
    public RectTransform[] destinoFinal;

    [Header("TEMPOS")]
    public float tempoGiro = 0.6f;
    public float tempoPuxarFolha = 0.5f;
    public float tempoMoverPasta = 0.6f;

    private PoseUI[] posicoesIniciais;
    private bool[] estadosOriginais;
    private bool preparado;
    private bool aberto;
    private bool animando;

    private struct PoseUI
    {
        public Vector3 posicao;
        public Quaternion rotacao;
        public Vector3 escala;
        public Vector2 tamanho;
    }

    void Start()
    {
        Preparar();
    }

    private bool Preparar()
    {
        if (preparado)
            return true;

        if (grupoAnimado == null || conteudoCreditos == null
            || !ConjuntoValido(partesAnimadas)
            || !ConjuntoValido(destinoAlinhado)
            || !ConjuntoValido(destinoFolhaPuxada)
            || !ConjuntoValido(destinoFinal))
        {
            Debug.LogWarning(
                "Preencha os objetos e as três partes de cada etapa dos créditos.",
                this
            );
            return false;
        }

        posicoesIniciais = Capturar(partesAnimadas);

        conteudoCreditos.SetActive(false);
        grupoAnimado.SetActive(false);

        preparado = true;
        return true;
    }

    private bool ConjuntoValido(RectTransform[] conjunto)
    {
        return conjunto != null
            && conjunto.Length == 3
            && conjunto[0] != null
            && conjunto[1] != null
            && conjunto[2] != null;
    }

    public void Abrir()
    {
        if (!Preparar() || aberto || animando)
            return;

        aberto = true;
        animando = true;

        estadosOriginais = new bool[esconderDuranteCreditos.Length];

        for (int i = 0; i < esconderDuranteCreditos.Length; i++)
        {
            GameObject objeto = esconderDuranteCreditos[i];

            if (objeto == null)
                continue;

            estadosOriginais[i] = objeto.activeSelf;
            objeto.SetActive(false);
        }

        grupoAnimado.SetActive(true);
        StartCoroutine(AbrirCreditos());
    }

    private IEnumerator AbrirCreditos()
    {
        yield return Mover(Capturar(destinoAlinhado), tempoGiro);
        yield return Mover(Capturar(destinoFolhaPuxada), tempoPuxarFolha);
        yield return Mover(Capturar(destinoFinal), tempoMoverPasta);

        conteudoCreditos.SetActive(true);
        animando = false;
    }

    public void Fechar()
    {
        if (!aberto || animando)
            return;

        animando = true;
        conteudoCreditos.SetActive(false);

        StartCoroutine(FecharCreditos());
    }

    private IEnumerator FecharCreditos()
    {
        yield return Mover(Capturar(destinoFolhaPuxada), tempoMoverPasta);
        yield return Mover(Capturar(destinoAlinhado), tempoPuxarFolha);
        yield return Mover(posicoesIniciais, tempoGiro);

        grupoAnimado.SetActive(false);

        for (int i = 0; i < esconderDuranteCreditos.Length; i++)
        {
            if (esconderDuranteCreditos[i] != null)
                esconderDuranteCreditos[i].SetActive(estadosOriginais[i]);
        }

        aberto = false;
        animando = false;
    }

    private PoseUI[] Capturar(RectTransform[] conjunto)
    {
        PoseUI[] poses = new PoseUI[3];

        for (int i = 0; i < 3; i++)
        {
            poses[i] = new PoseUI
            {
                posicao = conjunto[i].position,
                rotacao = conjunto[i].rotation,
                escala = conjunto[i].localScale,
                tamanho = conjunto[i].sizeDelta
            };
        }

        return poses;
    }

    private IEnumerator Mover(PoseUI[] destino, float duracao)
    {
        PoseUI[] inicio = Capturar(partesAnimadas);
        float tempo = 0f;
        duracao = Mathf.Max(0.01f, duracao);

        while (tempo < duracao)
        {
            tempo += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(
                0f, 1f, Mathf.Clamp01(tempo / duracao)
            );

            for (int i = 0; i < 3; i++)
            {
                RectTransform parte = partesAnimadas[i];

                parte.position = Vector3.Lerp(
                    inicio[i].posicao, destino[i].posicao, t
                );

                parte.rotation = Quaternion.Slerp(
                    inicio[i].rotacao, destino[i].rotacao, t
                );

                parte.localScale = Vector3.Lerp(
                    inicio[i].escala, destino[i].escala, t
                );

                parte.sizeDelta = Vector2.Lerp(
                    inicio[i].tamanho, destino[i].tamanho, t
                );
            }

            yield return null;
        }
    }
}