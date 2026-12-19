using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Unity.Services.LevelPlay;

// Prototipo de uma cena: mantenha este objeto ativo fora do popup.
[DisallowMultipleComponent]
public class AdsRecompensados : MonoBehaviour
{
    [Header("LevelPlay Android")]
    [SerializeField] private string appKey = "2868ec135";
    [SerializeField] private string adUnitId = "fykfikf2wq7omby6";

    [Header("Arraste os objetos do popup")]
    [SerializeField] private Button botaoAnuncio;
    [SerializeField] private Button botaoJogarNovamente;
    [SerializeField] private TMP_Text textoPontos;
    [SerializeField] private TMP_Text textoBotaoAnuncio;
    [SerializeField, Min(1)] private int pontosDaVitoria = 3;

    [Header("Somente no Editor; ignorado no Android")]
    [SerializeField] private bool simularNoEditor = true;

    private string etapa = "Awake";
    private float inicioEspera;
    private bool esperaExcedida;

    private LevelPlayRewardedAd anuncio;
    private Action removerEventos;
    private bool inicializado, carregando, pronto, exibindo;
    private bool rodadaTerminada, recompensado, falhou;
    private bool destruido;
    private int geracao;
    private int pontos;

    private bool Simulacao
    {
        get
        {
#if UNITY_EDITOR
            return simularNoEditor;
#else
            return false;
#endif
        }
    }

    private void Awake()
    {
        Registrar("ADS v2: componente ativo.");
        if (botaoAnuncio == null || botaoJogarNovamente == null ||
            textoPontos == null || textoBotaoAnuncio == null)
        {
            Debug.LogError("AdsRecompensados: preencha os quatro campos do popup.", this);
            Registrar("ERRO: faltam referencias do popup no Inspector.");
            enabled = false;
            return;
        }
        AtualizarInterface();
    }

    private void Start()
    {
        Registrar("Start executado. Plataforma: " + Application.platform);
        if (Simulacao)
        {
            inicializado = true;
            pronto = true;
            AtualizarInterface();
            return;
        }

        LevelPlay.OnInitSuccess += AoInicializar;
        LevelPlay.OnInitFailed += AoFalharInicializacao;
        Inicializar();
    }

    private void Inicializar()
    {
        carregando = true;
        falhou = false;
        ComecarEspera("Inicializando SDK");
        Registrar("Init chamado. App Key: " + appKey);
        AtualizarInterface();
        try { LevelPlay.Init(appKey); }
        catch (Exception erro) { RegistrarExcecao(erro); }
    }

    private void AoInicializar(LevelPlayConfiguration configuracao)
    {
        if (destruido || inicializado) return;
        Registrar("OnInitSuccess: SDK inicializado.");
        esperaExcedida = false;
        inicializado = true;
        CriarAnuncio();
    }

    private void AoFalharInicializacao(LevelPlayInitError erro)
    {
        if (destruido) return;
        carregando = false;
        falhou = true;
        Registrar("OnInitFailed: " + erro);
        Debug.LogWarning("LevelPlay: falha de inicializacao: " + erro);
        AtualizarInterface();
    }

    private void CriarAnuncio()
    {
        LiberarAnuncio();
        int minhaGeracao = geracao;
        bool tentativaIniciada = false;
        try { anuncio = new LevelPlayRewardedAd(adUnitId); }
        catch (Exception erro) { RegistrarExcecao(erro); return; }
        LevelPlayRewardedAd atual = anuncio;

        // Impede uma resposta atrasada de premiar a rodada seguinte.
        bool Valido() => !destruido && minhaGeracao == geracao;

        Action<LevelPlayAdInfo> carregou = info =>
        {
            if (!Valido()) return;
            carregando = false;
            pronto = true;
            falhou = false;
            esperaExcedida = false;
            Registrar("OnAdLoaded: anuncio pronto.");
            AtualizarInterface();
        };
        Action<LevelPlayAdError> falhaCarga = erro =>
        {
            if (!Valido()) return;
            carregando = pronto = false;
            falhou = true;
            Registrar("OnAdLoadFailed: " + erro);
            Debug.LogWarning("LevelPlay: falha ao carregar: " + erro);
            AtualizarInterface();
        };
        Action<LevelPlayAdInfo> mostrou = info =>
        {
            if (!Valido()) return;
            tentativaIniciada = true;
            Registrar("OnAdDisplayed: anuncio exibido.");
        };
        Action<LevelPlayAdInfo, LevelPlayAdError> falhaExibicao = (info, erro) =>
        {
            if (!Valido()) return;
            tentativaIniciada = false;
            exibindo = pronto = false;
            falhou = true;
            Registrar("OnAdDisplayFailed: " + erro);
            Debug.LogWarning("LevelPlay: falha ao mostrar: " + erro);
            AtualizarInterface();
        };
        Action<LevelPlayAdInfo, LevelPlayReward> premiou = (info, recompensa) =>
        {
            if (!Valido() || !tentativaIniciada) return;
            Registrar("OnAdRewarded: recompensa confirmada.");
            ConcederRecompensa();
        };
        Action<LevelPlayAdInfo> fechou = info =>
        {
            if (!Valido()) return;
            exibindo = false;
            // Nao premia ao fechar: a recompensa vem apenas de OnAdRewarded.
            // Nao zera tentativaIniciada: OnAdRewarded pode chegar apos OnAdClosed.
            if (!recompensado) CarregarAnuncio();
            AtualizarInterface();
        };

        atual.OnAdLoaded += carregou;
        atual.OnAdLoadFailed += falhaCarga;
        atual.OnAdDisplayed += mostrou;
        atual.OnAdDisplayFailed += falhaExibicao;
        atual.OnAdRewarded += premiou;
        atual.OnAdClosed += fechou;

        removerEventos = () =>
        {
            atual.OnAdLoaded -= carregou;
            atual.OnAdLoadFailed -= falhaCarga;
            atual.OnAdDisplayed -= mostrou;
            atual.OnAdDisplayFailed -= falhaExibicao;
            atual.OnAdRewarded -= premiou;
            atual.OnAdClosed -= fechou;
        };
        CarregarAnuncio();
    }

    private void CarregarAnuncio()
    {
        if (anuncio == null) return;
        pronto = falhou = false;
        carregando = true;
        ComecarEspera("Carregando anuncio");
        Registrar("LoadAd chamado. Unidade: " + adUnitId);
        AtualizarInterface();
        try { anuncio.LoadAd(); }
        catch (Exception erro) { RegistrarExcecao(erro); }
    }

    // Conecte ao evento Ao Completar do GerenciadorJogo.
    public void PrepararVitoria()
    {
        if (rodadaTerminada) return;
        rodadaTerminada = true;
        pontos = pontosDaVitoria;
        AtualizarInterface();
    }

    // Conecte ao On Click do botao de anuncio.
    public void MostrarAnuncio()
    {
        if (!enabled || !rodadaTerminada || recompensado || exibindo || carregando)
            return;

#if UNITY_EDITOR
        if (Simulacao)
        {
            exibindo = true;
            AtualizarInterface();
            bool concluiu = UnityEditor.EditorUtility.DisplayDialog(
                "SIMULACAO LOCAL - sem anuncio real",
                "Teste a recompensa do jogo. Esta janela nao valida a rede de anuncios.",
                "Simular conclusao", "Simular cancelamento");
            if (concluiu) ConcederRecompensa();
            exibindo = false;
            AtualizarInterface();
            return;
        }
#endif
        if (!inicializado)
        {
            Inicializar();
            return;
        }
        if (anuncio == null) { CriarAnuncio(); return; }
        if (!anuncio.IsAdReady()) { CarregarAnuncio(); return; }

        exibindo = true;
        pronto = false;
        AtualizarInterface();
        try { anuncio.ShowAd(); }
        catch (Exception erro) { RegistrarExcecao(erro); }
    }

    private void ConcederRecompensa()
    {
        if (!rodadaTerminada || recompensado) return;
        recompensado = true;
        // Regra deste prototipo: dobrar os pontos da rodada, uma unica vez.
        pontos = pontosDaVitoria * 2;
        AtualizarInterface();
    }

    // No Play Again, execute ANTES de GerenciadorJogo.JogarNovamente.
    public void PrepararNovaRodada()
    {
        if (exibindo) return;
        rodadaTerminada = recompensado = false;
        pontos = 0;
        if (Simulacao) pronto = true;
        else if (inicializado) CriarAnuncio();
        AtualizarInterface();
    }

    private void AtualizarInterface()
    {
        if (textoPontos != null) textoPontos.text = $"You earned {pontos} points!";
        if (botaoJogarNovamente != null) botaoJogarNovamente.interactable = !exibindo;
        if (botaoAnuncio != null)
            botaoAnuncio.interactable = rodadaTerminada && !recompensado &&
                !exibindo && !carregando && (pronto || falhou);
        if (textoBotaoAnuncio != null)
            textoBotaoAnuncio.text = recompensado ? "Reward claimed!" :
                exibindo ? "Ad in progress..." :
                falhou ? "Ad unavailable - Retry" :
                esperaExcedida ? "Ad currently unavailable" :
                !pronto ? (inicializado ? "Loading ad..." : "Starting ads...") :
                "Watch ad - Double points";
    }

    private void ComecarEspera(string novaEtapa)
    {
        etapa = novaEtapa;
        inicioEspera = Time.realtimeSinceStartup;
        esperaExcedida = false;
    }

    private void Update()
    {
        if (Simulacao || !carregando || esperaExcedida) return;
        if (Time.realtimeSinceStartup - inicioEspera < 30f) return;
        esperaExcedida = true;
        Registrar("30s sem resposta: " + etapa + ". Aguardando SDK.");
        // Um timeout local nao cancela a requisicao nativa. Nao duplicar Init/Load.
        AtualizarInterface();
    }

    private void RegistrarExcecao(Exception erro)
    {
        carregando = exibindo = pronto = false;
        falhou = true;
        Registrar("EXCECAO: " + erro.GetType().Name + ": " + erro.Message);
        Debug.LogException(erro, this);
        AtualizarInterface();
    }

    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
    private void Registrar(string mensagem)
    {
        Debug.Log("[FruitBasketAds] " + mensagem);
    }

    private void LiberarAnuncio()
    {
        geracao++;
        removerEventos?.Invoke();
        removerEventos = null;
        anuncio?.DestroyAd();
        anuncio = null;
        pronto = false;
    }

    private void OnDestroy()
    {
        destruido = true;
        LevelPlay.OnInitSuccess -= AoInicializar;
        LevelPlay.OnInitFailed -= AoFalharInicializacao;
        LiberarAnuncio();
    }
}
