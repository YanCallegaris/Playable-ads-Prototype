using UnityEngine;

// Anexe a Main Camera, com o Size original que funcionava em 1080 x 1920.
[RequireComponent(typeof(Camera))]
public class AjustarCameraVertical : MonoBehaviour
{
    [Header("Arraste somente o Sprite Renderer do Background")]
    [SerializeField] private SpriteRenderer fundo;

    private Camera cameraJogo;
    private float tamanhoOriginal;
    private float ultimoAspecto = -1f;

    private void Awake()
    {
        cameraJogo = GetComponent<Camera>();
        tamanhoOriginal = cameraJogo.orthographicSize;
        Ajustar();
    }

    private void LateUpdate() => Ajustar();

    private void Ajustar()
    {
        if (!cameraJogo.orthographic || cameraJogo.aspect <= 0) return;
        if (Mathf.Approximately(ultimoAspecto, cameraJogo.aspect)) return;
        ultimoAspecto = cameraJogo.aspect;
        // Preserva a largura do enquadramento 9:16 em celulares mais estreitos.
        cameraJogo.orthographicSize = tamanhoOriginal *
            Mathf.Max(1f, (9f / 16f) / cameraJogo.aspect);

        PreencherFundo();
    }

    private void PreencherFundo()
    {
        if (fundo == null || fundo.sprite == null) return;

        // Cena 2D: camera e background sem rotacao, fundo com Draw Mode Simple.
        Vector3 tamanho = fundo.bounds.size;
        if (tamanho.x <= 0f || tamanho.y <= 0f) return;

        float alturaVisivel = cameraJogo.orthographicSize * 2f;
        float larguraVisivel = alturaVisivel * cameraJogo.aspect;
        float fator = Mathf.Max(larguraVisivel / tamanho.x,
            alturaVisivel / tamanho.y) * 1.002f;

        // Escala uniforme: preenche a tela sem deformar o desenho.
        // Somente o cenario e ampliado; frutas e cestas ficam intactas.
        Vector3 escala = fundo.transform.localScale;
        fundo.transform.localScale = new Vector3(
            escala.x * fator, escala.y * fator, escala.z);

        Vector3 centro = fundo.bounds.center;
        Vector3 deslocamento = cameraJogo.transform.position - centro;
        deslocamento.z = 0f;
        fundo.transform.position += deslocamento;
    }
}
