using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CatalogoCartas : MonoBehaviour
{
    [System.Serializable]
    public class CartaDoCatalogo
    {
        public string nome;
        public Sprite arte;

        [TextArea(3, 10)]
        public string descricao;
    }

    public GameObject telaLista;
    public GameObject telaDetalhes;

    public Image cartaAmpliada;
    public TextMeshProUGUI descricaoCarta;

    public CartaDoCatalogo[] cartas;

    void OnEnable()
    {
        VoltarParaLista();
    }

    public void MostrarCarta(int indice)
    {
        if (cartas == null || indice < 0 || indice >= cartas.Length)
            return;

        CartaDoCatalogo carta = cartas[indice];

        cartaAmpliada.sprite = carta.arte;
        cartaAmpliada.preserveAspect = true;

        descricaoCarta.text =
            carta.nome + "\n\n" + carta.descricao;

        telaLista.SetActive(false);
        telaDetalhes.SetActive(true);
    }

    public void VoltarParaLista()
    {
        telaDetalhes.SetActive(false);
        telaLista.SetActive(true);

        cartaAmpliada.sprite = null;
        descricaoCarta.text = "";
    }
}