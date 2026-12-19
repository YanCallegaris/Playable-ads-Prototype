using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(BoxCollider2D))]
public class FrutaArrastavel : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [SerializeField] private TipoFruta tipo;
    [SerializeField] private GerenciadorJogo gerenciador;

    private SpriteRenderer imagem;
    private Vector3 posicaoInicial;
    private Vector3 deslocamento;
    private Vector3 posicaoDaRodada;
    private Plane planoArraste;
    private Camera cameraArraste;
    private int ordemOriginal;
    private bool arrastando;
    private bool concluida;

    private void Awake()
    {
        imagem = GetComponent<SpriteRenderer>();
        posicaoDaRodada = transform.position;
        ordemOriginal = imagem.sortingOrder;
    }

    public void OnBeginDrag(PointerEventData evento)
    {
        if (concluida || arrastando)
            return;

        cameraArraste = evento.pressEventCamera;

        if (cameraArraste == null)
            return;

        posicaoInicial = transform.position;
        planoArraste = new Plane(Vector3.forward, posicaoInicial);

        deslocamento = posicaoInicial - PosicaoNoMundo(evento);
        ordemOriginal = imagem.sortingOrder;
        imagem.sortingOrder = ordemOriginal + 100;

        arrastando = true;
    }

    public void OnDrag(PointerEventData evento)
    {
        if (!arrastando)
            return;

        transform.position = PosicaoNoMundo(evento) + deslocamento;
    }

    public void OnEndDrag(PointerEventData evento)
    {
        if (!arrastando)
            return;

        transform.position = PosicaoNoMundo(evento) + deslocamento;
        arrastando = false;
        imagem.sortingOrder = ordemOriginal;

        // Verifica se o centro da fruta está dentro da cesta correta.
        Collider2D[] encontrados =
            Physics2D.OverlapPointAll(transform.position);

        foreach (Collider2D encontrado in encontrados)
        {
            Cesta cesta = encontrado.GetComponent<Cesta>();

            if (cesta != null && cesta.tipo == tipo)
            {
                if (gerenciador == null)
                {
                    Debug.LogError(
                        "Associe o Gerenciador no Inspector da fruta.", this);
                    break;
                }

                concluida = true;
                gerenciador.RegistrarAcerto();
                gameObject.SetActive(false);
                return;
            }
        }

        transform.position = posicaoInicial;
    }

    private Vector3 PosicaoNoMundo(PointerEventData evento)
    {
        Ray raio = cameraArraste.ScreenPointToRay(evento.position);

        if (planoArraste.Raycast(raio, out float distancia))
            return raio.GetPoint(distancia);

        return transform.position;
    }

    public void Reiniciar()
    {
        arrastando = false;
        concluida = false;

        transform.position = posicaoDaRodada;
        imagem.sortingOrder = ordemOriginal;

        gameObject.SetActive(true);
    }

    private void OnDisable()
    {
        if (!arrastando)
            return;

        transform.position = posicaoInicial;
        imagem.sortingOrder = ordemOriginal;
        arrastando = false;
    }
}