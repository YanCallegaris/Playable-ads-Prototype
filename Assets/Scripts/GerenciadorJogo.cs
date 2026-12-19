using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class GerenciadorJogo : MonoBehaviour
{
    [Header("Contador")]
    [SerializeField] private TMP_Text textoContador;
    [SerializeField] private int totalFrutas = 3;

    [Header("Reinicio")]
    [SerializeField] private GameObject popupVitoria;
    [SerializeField] private GameObject textosDoJogo;
    [SerializeField] private FrutaArrastavel[] frutas;

    public UnityEvent aoCompletar;

    private int acertos;

    private void Start()
    {
        AtualizarContador();
    }

    public void RegistrarAcerto()
    {
        if (acertos >= totalFrutas)
            return;

        acertos++;
        AtualizarContador();

        if (acertos == totalFrutas)
        {
            Debug.Log("Todas as frutas foram organizadas!");
            aoCompletar?.Invoke();
        }
    }

    public void JogarNovamente()
    {
        acertos = 0;
        AtualizarContador();

        foreach (FrutaArrastavel fruta in frutas)
        {
            if (fruta != null)
                fruta.Reiniciar();
        }

        if (textosDoJogo != null)
            textosDoJogo.SetActive(true);

        if (popupVitoria != null)
            popupVitoria.SetActive(false);
    }

    private void AtualizarContador()
    {
        if (textoContador != null)
            textoContador.text = $"{acertos} / {totalFrutas}";
    }
}