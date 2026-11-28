using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// ============================================================================
// INVASAO ZUMBI NA CHAPADA DIAMANTINA  -  script unico
// Use na cena MainScene do pacote ZombieRural: crie um GameObject vazio
// (GameManager), adicione este script e arraste os sprite sheets nos campos.
//
// NOVIDADES DESTA VERSAO
//  - Slots de imagem: botoes PLAY / INFORMACOES / FECHAR, fundo da tela de selecao
//    (com efeito "velho": sepia + vinheta + textura opcional), cartoes, retratos,
//    painel de missao, botoes VOLTAR / COMECAR, caixa de fala e tela final.
//  - Sem "tela preta": o fundo escuro da mensagem foi removido, as faixas de cinema
//    e o escurecimento sao opcionais (desligados por padrao).
//  - Colisao automatica em casas, cercas, muros etc. (por nome do Tilemap, do objeto
//    OU da imagem). Veja o Console: "[Mapa]" e "[Colisao]".
//  - TRAJETORIA ate o helicoptero: o script calcula uma rota (A*) desviando de
//    casas/cercas e prende o jogador num corredor em volta dela. Nao da mais para
//    cortar caminho. (Desligue em "Limitar Trajetoria" ou ajuste a largura.)
//  - Nome de quem fala fica EM CIMA da caixa de fala.
//  - Letras dos DIALOGOS em preto (campo "Dialogo Texto Preto"), com painel claro.
//  - Municao e kit menores no chao (campos "Tamanho Municao" e "Tamanho Kit").
//  - Menos pixelado: filtro suave (bilinear) nas imagens (Suavizar Pixels).
//  - HUD do canto reorganizado em linhas (vida, municao, pontos, horda) e tempo.
//  - Arvores continuam atravessaveis, com parallax e transparencia perto do jogador.
//  - Seta do objetivo SEMPRE amarela.
//  - PERCURSO DESENHADO POR VOCE: no jogo, F5 marca pontos andando pelo caminho (F6 desfaz, F7 apaga,
//    F9 aplica e salva). A rota, a linha da missao, o corredor e a seta passam a seguir esse percurso.
//  - LINHA DA MISSAO: tecla Q (ou clique no quadro MISSAO) mostra uma linha de pontos amarelos
//    no chao, seguindo a rota ate o helicoptero, com a distancia no destino.
//  - O jogador passa por dentro dos zumbis (nao fica preso na horda) e o corredor da
//    trajetoria ficou mais largo (campo novo "Meia Largura Do Caminho" = 5).
//  - Se o personagem ficar parado apertando uma direcao, o Console e a tela dizem o que segura
//    ("[Preso]"). Tecla F3 liga/desliga a trajetoria durante o jogo.
// ============================================================================

[System.Serializable]
public class SheetsHeroi
{
    public Texture2D parado;        // Idle.png
    public Texture2D correndo;      // Run.png
    public Texture2D atirando;      // Attack1.png
    public Texture2D morrendo;      // Die.png
    public Texture2D corpoACorpo1;  // Attack3.png (usado quando a municao acaba)
    public Texture2D corpoACorpo2;  // Attack4.png (alterna com o Attack3)
}

[System.Serializable]
public class TipoZumbi
{
    public string nome = "Zumbi";
    public int vida = 2;
    public float velocidade = 1f;
    public int danoAoJogador = 8;
    public int pontos = 10;
    public float escala = 1f;
    public bool usaCorrida = false;   // true = usa a imagem Run em vez da Walk
    public Texture2D parado;          // Idle.png
    public Texture2D andando;         // Walk.png
    public Texture2D correndo;        // Run.png
    public Texture2D atacando;        // Attack1.png
    public Texture2D machucado;       // TakeDamage.png
    public Texture2D morrendo;        // Die.png

    public TipoZumbi() { }

    public TipoZumbi(string n, int v, float vel, int d, int p, float e, bool corr)
    {
        nome = n;
        vida = v;
        velocidade = vel;
        danoAoJogador = d;
        pontos = p;
        escala = e;
        usaCorrida = corr;
    }
}

public class InvasaoZumbi : MonoBehaviour
{
    // ------------------------------------------------------------ CONFIGURACAO

    [Header("PERSONAGENS: arraste os arquivos .png (sprite sheets) para os campos")]
    public SheetsHeroi capita;     // Capita Silva  (pasta Sobrevivente1)
    public SheetsHeroi capitao;    // Capitao Silva (pasta Sobrevivente2)

    [Header("ZUMBIS: 0 = Andarilho (Zombie1), 1 = Turista (Zombie2), 2 = Trabalhador Rural (Zombie3)")]
    public TipoZumbi[] tipos = new TipoZumbi[]
    {
        new TipoZumbi("Andarilho", 2, 1.0f, 8, 10, 1f, false),
        new TipoZumbi("Turista Infectado", 2, 2.6f, 10, 20, 0.95f, true),
        new TipoZumbi("Trabalhador Rural Infectado", 6, 1.4f, 18, 40, 1.15f, false)
    };

    // ---------------------------------------------------------- TELA 1 (PLAY)
    [Header("TELA 1 (PLAY / INFORMACOES): imagens")]
    [Tooltip("Imagem de fundo da tela inicial.")]
    public Texture2D fundoTitulo;
    [Tooltip("Logo/titulo que substitui o titulo desenhado por codigo (PNG com fundo transparente).")]
    public Texture2D imagemTitulo;
    [Range(0.2f, 1f)] public float larguraTitulo = 0.6f;       // fracao da largura da tela
    [Range(0.1f, 0.5f)] public float alturaMaxTitulo = 0.26f;  // fracao da altura da tela
    [Tooltip("Imagem do botao PLAY (se tiver o texto 'PLAY' desenhado na imagem, deixe 'Texto Sobre Imagens' desmarcado).")]
    public Texture2D imagemBotaoPlay;
    [Tooltip("Imagem do botao INFORMACOES.")]
    public Texture2D imagemBotaoInformacoes;
    [Tooltip("Fundo do painel de informacoes.")]
    public Texture2D fundoInformacoes;
    [Tooltip("Imagem do botao FECHAR (painel de informacoes).")]
    public Texture2D imagemBotaoFechar;
    [Tooltip("Escurece o fundo da tela inicial (0 = nada).")]
    [Range(0f, 0.8f)] public float escurecerFundoTitulo = 0f;
    [Tooltip("Escreve o texto do botao por cima da imagem (desmarque se a imagem ja tem texto).")]
    public bool textoSobreImagens = false;

    // ------------------------------------------------- TELA 2 (SELECAO)
    [Header("TELA 2 (depois do PLAY - selecao de personagem): imagens")]
    [Tooltip("Fundo da tela de selecao. Vazio = usa o fundo da tela inicial.")]
    public Texture2D fundoSelecao;
    [Tooltip("Textura de papel velho / granulado / riscos de filme (PNG ou JPG) desenhada por cima do fundo.")]
    public Texture2D texturaVelha;
    [Range(0f, 1f)] public float opacidadeTexturaVelha = 0.55f;
    [Tooltip("Aplica sepia e vinheta por codigo para dar aspecto de foto antiga.")]
    public bool efeitoEnvelhecido = true;
    [Range(0f, 1f)] public float intensidadeSepia = 0.22f;
    [Range(0f, 1f)] public float intensidadeVinheta = 0.45f;
    [Range(0f, 0.8f)] public float escurecerFundoSelecao = 0f;
    [Tooltip("Imagem do cartao do personagem (nao selecionado).")]
    public Texture2D fundoCartao;
    [Tooltip("Imagem do cartao do personagem selecionado.")]
    public Texture2D fundoCartaoSelecionado;
    [Tooltip("Retrato da Capita Silva (vazio = usa o sprite do jogo).")]
    public Texture2D retratoCapita;
    [Tooltip("Retrato do Capitao Silva (vazio = usa o sprite do jogo).")]
    public Texture2D retratoCapitao;
    [Tooltip("Fundo do painel MISSAO.")]
    public Texture2D fundoPainelMissao;
    public Texture2D imagemBotaoVoltar;
    public Texture2D imagemBotaoComecar;

    // ------------------------------------------------------------ HUD
    [Header("HUD (canto da tela): vida, municao, pontos e horda")]
    [Tooltip("Imagem de fundo do HUD. Vazio = painel escuro desenhado por codigo.")]
    public Texture2D fundoHud;
    [Range(0.15f, 0.6f)] public float larguraHud = 0.26f;   // fracao da largura da tela
    [Range(0.08f, 0.45f)] public float alturaHud = 0.24f;   // fracao da altura da tela
    [Tooltip("Espaco entre a borda da imagem de fundo e o conteudo (ajuste conforme a sua imagem).")]
    [Range(0f, 0.25f)] public float margemInternaHud = 0.07f;
    [Tooltip("Mostra tambem uma barrinha de vida em cima do personagem.")]
    public bool barraVidaSobreJogador = false;

    [Header("OPCIONAL")]
    public Texture2D clarao;                 // GunFire.png (clarao do tiro)
    public Sprite spriteMunicao;             // vazio = desenha um pacote de municao
    public Sprite spriteKit;                 // vazio = desenha um kit medico
    public GameObject[] prefabsZumbi;        // 3 prefabs (Zombie1, 2, 3) para os zumbis das ondas; vazio = cria por codigo

    [Header("TAMANHO DOS ITENS")]
    [Tooltip("Tamanho do pacote de municao no chao. Menor = mais pequeno.")]
    [Range(0.1f, 2f)] public float tamanhoMunicao = 0.35f;
    [Tooltip("Tamanho do kit medico no chao.")]
    [Range(0.1f, 2f)] public float tamanhoKit = 0.7f;
    [Tooltip("Tamanho da bala disparada (a bolinha amarela).")]
    [Range(0.03f, 0.5f)] public float escalaBala = 0.1f;

    [Header("TEXTO")]
    [Tooltip("Todas as letras da interface ficam pretas (exceto na tela de vitoria). Os paineis padrao ficam claros para dar leitura.")]
    public bool textoPreto = true;

    [Header("QUALIDADE VISUAL")]
    [Tooltip("Liga o filtro suave (bilinear) nas imagens dos personagens e da interface. Menos pixelado.")]
    public bool suavizarPixels = true;
    [Tooltip("Aplica o filtro suave tambem no mapa (chao, casas, arvores). Se aparecerem linhas entre os tiles, desmarque.")]
    public bool suavizarMapa = true;

    [Header("Regras do jogo")]
    public float tempoLimite = 420f;         // segundos (esgotar = derrota)
    public int vidaMaxima = 100;
    public int municaoInicial = 30;
    public int municaoMaxima = 60;
    public int municaoPorPacote = 12;
    public int curaPorKit = 30;

    [Header("Jogador")]
    public float velocidadeJogador = 3.2f;
    public float cadenciaTiro = 0.22f;
    public float velocidadeBala = 14f;
    public float alcanceBala = 12f;
    public int danoBala = 1;
    [Tooltip("Troca os colisores do Player por um circulo pequeno nos pes (evita ficar preso).")]
    public bool colisorPequenoJogador = true;
    public float raioColisorJogador = 0.12f;
    public Vector2 deslocamentoColisorJogador = new Vector2(0f, -0.1f);

    [Header("Corpo a corpo (Attack3 e Attack4)")]
    [Tooltip("Dano de cada golpe. O tiro causa 1.")]
    public int danoCorpo = 2;
    public float alcanceCorpo = 1.1f;
    public float cadenciaCorpo = 0.45f;

    [Header("Zumbis")]
    [Tooltip("Multiplica a velocidade de todos os zumbis. Menor = mais lentos.")]
    [Range(0.2f, 1.5f)] public float velocidadeZumbis = 0.6f;
    public float raioAtivacaoHorda = 7f;
    public float raioVisao = 9f;
    public float alcanceAtaque = 0.7f;
    public float intervaloAtaque = 1f;
    public float raioCorpoZumbi = 0.15f;
    [Tooltip("O jogador passa POR DENTRO dos zumbis (eles nao fecham mais o caminho). O dano continua por proximidade.")]
    public bool jogadorAtravessaZumbis = true;
    [Range(0f, 1f)] public float chanceMunicao = 0.5f;
    [Range(0f, 1f)] public float chanceKit = 0.15f;
    public float[] ondasX = new float[] { -16f, -11f, -6f, -1f, 4f, 8f };
    public int zumbisPorOnda = 4;

    [Header("Cutscenes")]
    public bool usarCutscenes = true;
    [Tooltip("Distancia da horda final que dispara a cutscene de aviso.")]
    public float raioAvisoHorda = 14f;
    [Tooltip("Imagem da caixa de fala (vazio = painel desenhado por codigo). Se as letras forem pretas, use uma imagem CLARA.")]
    public Texture2D fundoCaixaFala;
    [Tooltip("Letras da caixa de fala em preto (o painel fica claro para dar leitura). Desmarque para voltar ao visual antigo (branco no escuro).")]
    public bool dialogoTextoPreto = true;
    [Tooltip("Faixas pretas de cinema em cima e embaixo durante as cutscenes.")]
    public bool barrasCinema = false;
    [Tooltip("Escurece a tela na cutscene de derrota.")]
    public bool escurecerCenas = false;

    [Header("TELA FINAL (vitoria / derrota)")]
    [Tooltip("Imagem de fundo da tela final (vazio = so um leve escurecimento).")]
    public Texture2D fundoFim;
    [Range(0f, 0.9f)] public float opacidadeFundoFim = 0.35f;

    [Header("TRAJETORIA ATE O HELICOPTERO (impede cortar caminho)")]
    [Tooltip("Calcula uma rota ate o helicoptero (desviando de casas e cercas) e prende o jogador num corredor em volta dela.")]
    public bool limitarTrajetoria = true;
    [Tooltip("Meia-largura do corredor, em unidades. Maior = mais liberdade (5 = corredor de 10 unidades).")]
    [Range(1f, 15f)] public float meiaLarguraDoCaminho = 5f;
    [Tooltip("Tamanho das celulas da grade usada para calcular a rota (menor = mais preciso e mais lento).")]
    [Range(0.25f, 1.5f)] public float tamanhoCelulaRota = 0.5f;
    [Tooltip("OPCIONAL: pontos pelos quais a rota deve passar, na ordem (crie GameObjects vazios no mapa e arraste aqui).")]
    public Transform[] pontosDaRota;
    [Tooltip("Desenha a rota em amarelo na aba Scene.")]
    public bool mostrarRotaNoEditor = true;

    [Header("LINHA DA MISSAO (como num quest de RPG)")]
    [Tooltip("Aperte a tecla Q (ou clique no quadro MISSAO) para mostrar/esconder a linha amarela ate o destino.")]
    public bool linhaMissaoLigadaNoInicio = false;
    [Tooltip("Distancia entre os pontinhos da linha, em unidades do mundo.")]
    [Range(0.3f, 2f)] public float espacamentoLinhaMissao = 0.6f;

    [Header("PERCURSO DA MISSAO (o caminho que VOCE desenha)")]
    [Tooltip("Usa o percurso que voce DESENHOU no print do mapa (ja embutido no script): comeca no ponto de partida, da a volta pelo sul e pelo leste e sobe ate o X do helicoptero. Desmarque para usar a rota mais curta ou os pontos gravados.")]
    public bool usarPercursoDesenhado = true;
    [Tooltip("Pontos do percurso, EM ORDEM, em coordenadas do mundo. O helicoptero e o ultimo ponto automaticamente. Vazio = rota mais curta.")]
    public Vector2[] pontosManuais;
    [Tooltip("Nome de um objeto vazio da cena cujos FILHOS sao os pontos do percurso, em ordem (alternativa a 'Pontos Da Rota').")]
    public string nomeObjetoRota = "Rota";
    [Tooltip("Liga as teclas de gravacao no jogo: F5 marca ponto, F6 desfaz, F7 apaga tudo, F9 aplica e salva.")]
    public bool permitirGravarRota = true;

    [Header("Arvores e vegetacao: atravessaveis, com efeito parallax")]
    [Tooltip("Liga o parallax e a transparencia das copas. (As arvores deixam de bloquear mesmo com isto desligado, a nao ser que 'Arvores Bloqueiam' esteja marcado.)")]
    public bool ativarParallax = true;
    [Tooltip("Palavras EXTRAS (alem das que ja vem no script) para reconhecer arvore pelo nome do objeto, do Tilemap ou da imagem.")]
    public string[] palavrasAtravessar = new string[]
    {
        "tree", "arvore", "árvore", "bush", "arbusto", "foliage", "folhagem", "forest", "floresta",
        "canopy", "copa", "palm", "palmeira", "pinheiro", "vegetation", "vegetacao", "vegetação"
    };
    [Tooltip("Forca do parallax. As copas sao ampliadas em volta da camera (perspectiva). 0 = desliga.")]
    [Range(0f, 0.15f)] public float intensidadeParallax = 0.05f;
    [Tooltip("Opacidade das arvores que estao em cima do personagem (menor = mais transparente).")]
    [Range(0.05f, 1f)] public float opacidadeSobCopa = 0.35f;
    [Tooltip("Distancia (em unidades do mundo) ao redor do personagem em que as arvores ficam transparentes.")]
    public float raioCopaMundo = 1.6f;
    [Tooltip("Ordem de desenho da copa quando ela esta na frente do personagem (maior que 9).")]
    public int ordemCopas = 20;
    [Tooltip("Reconhece arvore/casa/cerca tambem pelo nome da IMAGEM (sprite) usada no tile/objeto.")]
    public bool detectarPelaImagem = true;
    [Tooltip("Se o personagem ficar parado contra algo que nao seja parede/casa/cerca, o script libera a passagem (e avisa no Console).")]
    public bool liberarObstaculosDecorativos = true;
    [Tooltip("Marque so se quiser que as arvores voltem a bloquear o personagem.")]
    public bool arvoresBloqueiam = false;

    [Header("Colisao do mapa (paredes, casas, cercas...)")]
    [Tooltip("Cria colisores nas casas, cercas, muros etc. (tilemaps e objetos soltos). Desligado por padrao.")]
    public bool colisaoCasasECercas = false;
    [Tooltip("Junta os colisores dos tiles em formas unicas (Composite). Evita 'quinas' que seguram o personagem.")]
    public bool mesclarColisores = true;
    [Tooltip("Altura do colisor das casas/cercas soltas, em fracao da imagem (0.5 = so a metade de baixo, boa para vista de cima).")]
    [Range(0.15f, 1f)] public float alturaColisorObjetos = 0.5f;
    [Tooltip("Palavras EXTRAS (alem das que ja vem no script) para reconhecer casa/cerca/parede pelo nome.")]
    public string[] palavrasColisao = new string[]
    {
        "wall", "parede", "muro", "fence", "cerca", "rock", "pedra",
        "house", "casa", "building", "predio", "prédio", "obstacle", "obstaculo", "obstáculo",
        "collision", "colisao", "colisão", "solid", "water", "agua", "água", "mountain", "montanha",
        "cliff", "border", "borda"
    };

    [Header("Camera")]
    public float tamanhoCamera = 4f;
    public float suavidadeCamera = 8f;
    public bool limitarCamera = true;

    [Header("Avancado")]
    public int colunasSheet = 15;
    public int linhasSheet = 8;
    public float pixelsPorUnidade = 100f;
    public float raioHelicoptero = 2f;

    // palavras sempre ativas (nao dependem do que esta salvo no Inspector)
    static readonly string[] palavrasBaseVegetacao = new string[]
    {
        "tree", "arvore", "árvore", "bush", "arbusto", "foliage", "folhagem", "forest", "floresta",
        "canopy", "copa", "palm", "palmeira", "pine", "spruce", "conifer", "pinheiro", "tronco", "trunk",
        "vegetation", "vegetacao", "vegetação", "shrub", "hedge"
    };
    // nomes que contem "tree" por acaso e NAO sao arvore (ex.: street)
    static readonly string[] palavrasExcecao = new string[] { "street", "automat", "tomato" };

    // casas, cercas, muros... sempre ativas
    static readonly string[] palavrasBaseColisao = new string[]
    {
        "wall", "parede", "muro", "fence", "cerca", "fencing", "house", "casa", "building", "predio", "prédio",
        "barn", "celeiro", "shed", "galpao", "galpão", "cabin", "cabana", "church", "igreja", "gate", "portao", "portão",
        "roof", "telhado", "stone", "pedra", "rock", "cliff", "mountain", "montanha", "brick", "tijolo",
        "obstacle", "obstaculo", "obstáculo", "collision", "colisao", "colisão", "solid"
    };
    // nomes que parecem obstaculo mas sao chao
    static readonly string[] palavrasExcecaoColisao = new string[]
    {
        "ground", "road", "grass", "floor", "chao", "chão", "estrada", "grama", "path", "shadow", "sombra", "dirt"
    };

    // ------------------------------------------------------------ TIPOS INTERNOS

    enum Estado { Titulo, Selecao, Cutscene, Jogando, Vitoria, Derrota }

    class Fala
    {
        public string quem;
        public string texto;
        public Fala(string q, string t) { quem = q; texto = t; }
    }

    class Zumbi
    {
        public GameObject go;
        public Transform t;
        public SpriteRenderer sr;
        public Rigidbody2D rb;
        public Collider2D col;
        public int tipo;
        public int vida;
        public bool horda, acordado, morto;
        public float tAtq, tMachucado, tMorte, anim;
        public int dir;
        public int estado = -1;   // 0 parado, 1 andando, 2 atacando, 3 machucado
        public Vector2 mover;
    }

    class SpritesTipo
    {
        public Sprite[][] parado, andando, correndo, atacando, machucado, morrendo;
    }

    class Bala
    {
        public Transform t;
        public Vector2 dir;
        public float dist;
    }

    class Item
    {
        public Transform t;
        public int tipo;      // 0 municao, 1 kit
        public float baseY, fase;
    }

    class Particula
    {
        public Transform t;
        public SpriteRenderer sr;
        public Vector2 vel;
        public float vida, total;
    }

    // objeto solto (sprite) de vegetacao, com parallax e ordem de desenho dinamica
    class ObjVegetacao
    {
        public Transform t;
        public SpriteRenderer sr;
        public Vector3 basePos;
        public float pe;          // altura (y) dos "pes" do objeto
        public int ordemAtras;
        public Color corBase;
    }

    // tilemap de vegetacao (copas) que fica por cima do personagem
    class CopaTilemap
    {
        public Tilemap tm;
        public Vector3 basePos;
        public Vector3 baseScale;
        public Dictionary<Vector3Int, float> alfa = new Dictionary<Vector3Int, float>();
    }

    // ------------------------------------------------------------ ESTADO

    static int heroiEscolhido = 0;
    static bool pularMenu = false;

    const float duracaoCorpo = 0.5f;     // 15 quadros a 30 fps
    const float velTexto = 45f;          // letras por segundo nas cutscenes

    Estado estado = Estado.Titulo;
    bool mostrarInfo;
    Camera cam;

    GameObject jogador;
    Transform jt;
    SpriteRenderer jsr;
    Rigidbody2D jrb;
    Collider2D jcol;
    Transform helicoptero;

    Sprite[][] sParado, sCorrendo, sAtirando, sMorrendo, sClarao, sCorpo1, sCorpo2, sCorpoAtual;
    SpritesTipo[] spritesTipos;

    readonly List<Zumbi> zumbis = new List<Zumbi>();
    readonly Dictionary<Collider2D, Zumbi> porCollider = new Dictionary<Collider2D, Zumbi>();
    readonly List<Bala> balas = new List<Bala>();
    readonly List<Item> itens = new List<Item>();
    readonly List<Particula> particulas = new List<Particula>();
    readonly Dictionary<Texture2D, Sprite[][]> cache = new Dictionary<Texture2D, Sprite[][]>();
    readonly List<ObjVegetacao> vegetacao = new List<ObjVegetacao>();
    readonly List<CopaTilemap> copas = new List<CopaTilemap>();
    readonly HashSet<Vector3Int> alvoCopa = new HashSet<Vector3Int>();
    readonly List<Vector3Int> chavesCopa = new List<Vector3Int>();
    readonly HashSet<Collider2D> liberados = new HashSet<Collider2D>();
    readonly HashSet<Collider2D> paredes = new HashSet<Collider2D>();   // colisores de casas/cercas: nunca sao liberados
    float tPreso;
    float tParado, tAvisoParado;
    bool linhaMissao;
    Rect rectMissao;
    readonly List<Vector2> ptsSeta = new List<Vector2>();
    readonly List<Vector2> pontosGravados = new List<Vector2>();
    bool gravandoRota;
    Vector2 posInicial;
    const string chaveRota = "InvasaoZumbi_Rota";
    readonly List<Vector2> ptsLinha = new List<Vector2>();

    GameObject claraoGO;
    SpriteRenderer claraoSR;

    PhysicsMaterial2D semAtrito;
    static Sprite sprCirculo, sprMunicaoGerado, sprKitGerado;
    static Texture2D texVinheta;

    Vector2 entrada, mira = Vector2.right;
    int jdir;
    float jAnim, tTiro, tAtirando, tFlashJogador, tClarao, tShake, tMorteJogador, tEmergencia, tCorpo;
    bool golpeAlternado;
    int vida, municao, pontos, abates, hordaTotal, hordaRestante;
    float tempoRestante;
    bool helicopteroLiberado, jogadorMorto;
    bool[] ondaFeita;
    string msg = "";
    float tMsg;
    string motivoFim = "";

    // cutscenes
    Fala[] cenaAtual;
    int idxFala;
    float tFala, tCena;
    Estado destinoCena = Estado.Jogando;
    bool cenaEscura;
    bool avisoHorda, avisoSemMunicao;

    Bounds limites;
    bool temLimites;

    // trajetoria
    readonly List<Vector2> rota = new List<Vector2>();
    bool rotaPronta;
    float tRotaPendente;
    bool naBordaRota;
    float tAvisoRota;
    Vector2 rotaMin;
    float rotaCel;
    int rotaNx, rotaNy;
    byte[] rotaEstado;   // 0 desconhecido, 1 livre, 2 bloqueado
    byte[] rotaPerto;    // 0 desconhecido, 1 longe de obstaculos, 2 perto
    ContactFilter2D filtroRota;
    readonly Collider2D[] bufferRota = new Collider2D[32];

    // ------------------------------------------------------------ INICIO

    void Start()
    {
        cam = Camera.main;
        if (cam == null)
        {
            Debug.LogError("Nao achei a Main Camera (tag MainCamera).");
            enabled = false;
            return;
        }

        jogador = GameObject.Find("Player");
        if (jogador == null)
        {
            Debug.LogError("Nao achei o objeto 'Player' na cena. Abra a cena MainScene.");
            enabled = false;
            return;
        }

        PrepararCena();

        if (pularMenu)
        {
            pularMenu = false;
            Comecar();
        }
        else
        {
            estado = Estado.Titulo;
        }
    }

    void PrepararCena()
    {
        // material de fisica sem atrito (uso de PhysicsMaterial2D)
        semAtrito = new PhysicsMaterial2D("SemAtrito");
        semAtrito.friction = 0f;
        semAtrito.bounciness = 0f;

        CarregarRotaSalva();

        // interface antiga da cena fica desligada: a UI deste script a substitui
        GameObject canvas = GameObject.Find("Canvas");
        if (canvas != null) canvas.SetActive(false);

        // camera: desliga os scripts de camera antigos e usa o controle deste script
        foreach (MonoBehaviour mb in cam.GetComponents<MonoBehaviour>())
        {
            if (mb == null) continue;
            string n = mb.GetType().Name;
            if (n == "PixelPerfectCamera" || n == "SmoothCameraFollow") mb.enabled = false;
        }
        cam.orthographic = true;
        cam.orthographicSize = tamanhoCamera;

        // jogador
        jt = jogador.transform;
        foreach (MonoBehaviour mb in jogador.GetComponents<MonoBehaviour>())
            if (mb != null) mb.enabled = false;
        foreach (Animator an in jogador.GetComponentsInChildren<Animator>())
            an.enabled = false;
        foreach (SpriteRenderer s in jogador.GetComponentsInChildren<SpriteRenderer>())
            if (s.gameObject != jogador) s.enabled = false;

        jsr = jogador.GetComponent<SpriteRenderer>();
        if (jsr == null) jsr = jogador.AddComponent<SpriteRenderer>();
        jsr.sortingOrder = 6;

        jrb = jogador.GetComponent<Rigidbody2D>();
        if (jrb == null) jrb = jogador.AddComponent<Rigidbody2D>();
        jrb.bodyType = RigidbodyType2D.Dynamic;
        jrb.gravityScale = 0f;
        jrb.constraints = RigidbodyConstraints2D.FreezeRotation;
        jrb.interpolation = RigidbodyInterpolation2D.Interpolate;
        jrb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        // colisor do jogador: um circulo pequeno nos pes passa melhor entre os obstaculos
        if (colisorPequenoJogador)
        {
            foreach (Collider2D c in jogador.GetComponentsInChildren<Collider2D>()) c.enabled = false;
            CircleCollider2D cc = jogador.AddComponent<CircleCollider2D>();
            cc.radius = raioColisorJogador;
            cc.offset = deslocamentoColisorJogador;
            jcol = cc;
        }
        else
        {
            jcol = jogador.GetComponent<Collider2D>();
            if (jcol == null)
            {
                CircleCollider2D cc = jogador.AddComponent<CircleCollider2D>();
                cc.radius = 0.12f;
                jcol = cc;
            }
        }
        jcol.sharedMaterial = semAtrito;

        // colisao do mapa + vegetacao atravessavel + casas/cercas soltas
        ConfigurarColisaoMapa();
        ConfigurarVegetacaoSolta();
        ConfigurarColisaoSoltos();

        // visual menos pixelado
        SuavizarTexturas();

        // helicoptero
        GameObject heli = GameObject.Find("Helicoptero");
        if (heli != null) helicoptero = heli.transform;

        // sprites dos tipos de zumbi
        spritesTipos = new SpritesTipo[tipos.Length];
        for (int i = 0; i < tipos.Length; i++)
        {
            SpritesTipo st = new SpritesTipo();
            st.parado = Fatiar(tipos[i].parado);
            st.andando = Fatiar(tipos[i].andando);
            st.correndo = Fatiar(tipos[i].correndo);
            st.atacando = Fatiar(tipos[i].atacando);
            st.machucado = Fatiar(tipos[i].machucado);
            st.morrendo = Fatiar(tipos[i].morrendo);
            spritesTipos[i] = st;
        }

        // zumbis ja colocados na cena (a horda final)
        SpriteRenderer[] todos = FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None);
        foreach (SpriteRenderer sr in todos)
        {
            string n = sr.gameObject.name;
            if (!n.StartsWith("Zombie")) continue;
            int tipo = n.StartsWith("Zombie1") ? 0 : (n.StartsWith("Zombie2") ? 1 : 2);
            if (tipo >= tipos.Length) tipo = 0;
            AdotarZumbi(sr.gameObject, tipo, true);
        }
        hordaTotal = hordaRestante = CountHorda();

        // clarao do tiro
        sClarao = Fatiar(clarao);
        claraoGO = new GameObject("ClaraoTiro");
        claraoSR = claraoGO.AddComponent<SpriteRenderer>();
        claraoSR.sortingOrder = 7;
        claraoGO.SetActive(false);

        CalcularLimites();

        // a camera ja comeca no jogador
        Vector3 p = jt.position;
        cam.transform.position = new Vector3(p.x, p.y, -10f);

        // imagem inicial do jogador (parado) para a tela de selecao
        AplicarHeroi(heroiEscolhido);
    }

    // ---------------------------------------------------------- QUALIDADE VISUAL

    static void Suave(Texture t)
    {
        if (t != null) t.filterMode = FilterMode.Bilinear;
    }

    void SuavizarTexturas()
    {
        if (!suavizarPixels) return;

        SheetsHeroi[] hs = new SheetsHeroi[] { capita, capitao };
        foreach (SheetsHeroi h in hs)
        {
            if (h == null) continue;
            Suave(h.parado); Suave(h.correndo); Suave(h.atirando);
            Suave(h.morrendo); Suave(h.corpoACorpo1); Suave(h.corpoACorpo2);
        }
        foreach (TipoZumbi tp in tipos)
        {
            if (tp == null) continue;
            Suave(tp.parado); Suave(tp.andando); Suave(tp.correndo);
            Suave(tp.atacando); Suave(tp.machucado); Suave(tp.morrendo);
        }
        Suave(clarao);

        // imagens da interface
        Suave(fundoTitulo); Suave(imagemTitulo); Suave(imagemBotaoPlay); Suave(imagemBotaoInformacoes);
        Suave(fundoInformacoes); Suave(imagemBotaoFechar); Suave(fundoSelecao); Suave(texturaVelha);
        Suave(fundoCartao); Suave(fundoCartaoSelecionado); Suave(retratoCapita); Suave(retratoCapitao);
        Suave(fundoPainelMissao); Suave(imagemBotaoVoltar); Suave(imagemBotaoComecar); Suave(fundoHud);
        Suave(fundoCaixaFala); Suave(fundoFim);
        if (spriteMunicao != null) Suave(spriteMunicao.texture);
        if (spriteKit != null) Suave(spriteKit.texture);

        if (!suavizarMapa) return;

        HashSet<Texture> vistas = new HashSet<Texture>();
        foreach (SpriteRenderer sr in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            if (sr.sprite != null && vistas.Add(sr.sprite.texture)) Suave(sr.sprite.texture);

        foreach (Tilemap tm in FindObjectsByType<Tilemap>(FindObjectsSortMode.None))
        {
            foreach (Vector3Int p in tm.cellBounds.allPositionsWithin)
            {
                if (!tm.HasTile(p)) continue;
                Sprite sp = tm.GetSprite(p);
                if (sp != null && vistas.Add(sp.texture)) Suave(sp.texture);
            }
        }
    }

    // ---------------------------------------------------------- RECONHECIMENTO POR NOME

    // ---- arvores (nome do objeto, do pai ou da imagem)

    bool NomeVegTexto(string baixo)
    {
        if (string.IsNullOrEmpty(baixo)) return false;
        foreach (string e in palavrasExcecao)
            if (baixo.Contains(e)) return false;
        foreach (string p in palavrasBaseVegetacao)
            if (baixo.Contains(p)) return true;
        if (palavrasAtravessar != null)
            foreach (string p in palavrasAtravessar)
                if (!string.IsNullOrEmpty(p) && baixo.Contains(p.ToLower())) return true;
        return false;
    }

    bool EhNomeVegetacao(Transform t, int niveis)
    {
        int n = 0;
        while (t != null && n < niveis)
        {
            if (NomeVegTexto(t.name.ToLower())) return true;
            t = t.parent;
            n++;
        }
        return false;
    }

    // ---- casas, cercas, muros...

    bool NomeColTexto(string baixo)
    {
        if (string.IsNullOrEmpty(baixo)) return false;
        foreach (string e in palavrasExcecaoColisao)
            if (baixo.Contains(e)) return false;
        foreach (string p in palavrasBaseColisao)
            if (baixo.Contains(p)) return true;
        if (palavrasColisao != null)
            foreach (string p in palavrasColisao)
                if (!string.IsNullOrEmpty(p) && baixo.Contains(p.ToLower())) return true;
        return false;
    }

    bool EhNomeColisao(Transform t, int niveis)
    {
        int n = 0;
        while (t != null && n < niveis)
        {
            if (NomeColTexto(t.name.ToLower())) return true;
            t = t.parent;
            n++;
        }
        return false;
    }

    // fracao dos tiles do Tilemap cuja imagem tem nome de arvore
    float ProporcaoSpritesVegetacao(Tilemap tm)
    {
        if (!detectarPelaImagem) return 0f;
        int total = 0, veg = 0;
        foreach (Vector3Int p in tm.cellBounds.allPositionsWithin)
        {
            if (!tm.HasTile(p)) continue;
            Sprite sp = tm.GetSprite(p);
            if (sp == null) continue;
            total++;
            if (NomeVegTexto(sp.name.ToLower())) veg++;
        }
        return total == 0 ? 0f : (float)veg / total;
    }

    // alguns nomes de imagens do tilemap (para o Console ajudar a achar o que e casa/cerca)
    string AmostraSprites(Tilemap tm, int max)
    {
        HashSet<string> nomes = new HashSet<string>();
        foreach (Vector3Int p in tm.cellBounds.allPositionsWithin)
        {
            if (nomes.Count >= max) break;
            if (!tm.HasTile(p)) continue;
            Sprite sp = tm.GetSprite(p);
            if (sp != null) nomes.Add(sp.name);
        }
        return string.Join(", ", new List<string>(nomes).ToArray());
    }

    // tira o colisor dos tiles cuja imagem e de arvore (em um tilemap misturado)
    int RemoverColisaoTilesVegetacao(Tilemap tm, bool varrerTudo, Vector2 centro, float raio)
    {
        if (!detectarPelaImagem) return 0;

        BoundsInt bi = tm.cellBounds;
        if (!varrerTudo)
        {
            Vector3 cs = tm.cellSize;
            Vector3 ls = tm.transform.lossyScale;
            float lado = Mathf.Max(0.05f, Mathf.Min(Mathf.Abs(cs.x * ls.x), Mathf.Abs(cs.y * ls.y)));
            int r = Mathf.CeilToInt(raio / lado) + 1;
            Vector3Int c0 = tm.WorldToCell(centro);
            bi = new BoundsInt(c0.x - r, c0.y - r, bi.zMin, 2 * r + 1, 2 * r + 1, Mathf.Max(1, bi.size.z));
        }

        int n = 0;
        foreach (Vector3Int p in bi.allPositionsWithin)
        {
            if (!tm.HasTile(p)) continue;
            Sprite sp = tm.GetSprite(p);
            if (sp == null || !NomeVegTexto(sp.name.ToLower())) continue;
            if (tm.GetColliderType(p) == Tile.ColliderType.None) continue;
            tm.SetColliderType(p, Tile.ColliderType.None);
            n++;
        }
        return n;
    }

    // tilemap "misto": so os tiles cuja imagem e casa/cerca/muro ganham colisor
    int ColisaoSoTilesObstaculo(Tilemap tm)
    {
        List<Vector3Int> alvo = new List<Vector3Int>();
        List<Vector3Int> resto = new List<Vector3Int>();
        foreach (Vector3Int p in tm.cellBounds.allPositionsWithin)
        {
            if (!tm.HasTile(p)) continue;
            Sprite sp = tm.GetSprite(p);
            if (sp == null) continue;
            if (NomeColTexto(sp.name.ToLower())) alvo.Add(p);
            else resto.Add(p);
        }
        if (alvo.Count == 0) return 0;

        foreach (Vector3Int p in resto)
            if (tm.GetColliderType(p) != Tile.ColliderType.None) tm.SetColliderType(p, Tile.ColliderType.None);
        foreach (Vector3Int p in alvo)
            tm.SetColliderType(p, Tile.ColliderType.Grid);

        CriarColisorTilemap(tm);
        return alvo.Count;
    }

    // cria colisores nos tilemaps de parede, cerca, casa etc.
    // Tilemaps de vegetacao ficam SEM colisor e passam a ser desenhados por cima do personagem.
    void ConfigurarColisaoMapa()
    {
        copas.Clear();
        bool atravessar = !arvoresBloqueiam;
        int comColisao = 0;
        Tilemap[] mapas = FindObjectsByType<Tilemap>(FindObjectsSortMode.None);
        foreach (Tilemap tm in mapas)
        {
            string nome = tm.gameObject.name;

            // vegetacao: atravessavel
            bool pelaImagem = false;
            bool veg = false;
            if (atravessar || ativarParallax)
            {
                veg = EhNomeVegetacao(tm.transform, 3);
                if (!veg && ProporcaoSpritesVegetacao(tm) >= 0.6f) { veg = true; pelaImagem = true; }
            }

            if (veg)
            {
                if (atravessar)
                    foreach (Collider2D c in tm.GetComponents<Collider2D>()) c.enabled = false;

                if (ativarParallax)
                {
                    TilemapRenderer tr = tm.GetComponent<TilemapRenderer>();
                    if (tr != null) tr.sortingOrder = ordemCopas;

                    CopaTilemap ct = new CopaTilemap();
                    ct.tm = tm;
                    ct.basePos = tm.transform.position;
                    ct.baseScale = tm.transform.localScale;
                    copas.Add(ct);
                }
                Debug.Log("[Mapa] Tilemap '" + nome + "' = VEGETACAO" + (pelaImagem ? " (reconhecido pela imagem)" : "")
                          + " (sem colisor" + (ativarParallax ? ", parallax e transparencia" : "") + ")");
                continue;
            }

            // tilemap misto: tira so o colisor dos tiles que sao arvore
            if (atravessar)
            {
                int tirados = RemoverColisaoTilesVegetacao(tm, true, Vector2.zero, 0f);
                if (tirados > 0) Debug.Log("[Mapa] Tilemap '" + nome + "': " + tirados + " tile(s) de arvore sem colisor");
            }

            bool tem = tm.GetComponent<Collider2D>() != null;
            bool casa = EhNomeColisao(tm.transform, 2);

            string acao = "";
            if (casa)
            {
                if (!tem && colisaoCasasECercas)
                {
                    CriarColisorTilemap(tm);
                    acao = "  -> colisor criado (pelo nome do Tilemap)";
                    comColisao++;
                }
                else if (tem)
                {
                    foreach (Collider2D c in tm.GetComponents<Collider2D>()) { c.enabled = true; paredes.Add(c); }
                    comColisao++;
                }
            }
            else if (!tem && colisaoCasasECercas && detectarPelaImagem)
            {
                int n = ColisaoSoTilesObstaculo(tm);
                if (n > 0)
                {
                    acao = "  -> " + n + " tile(s) de casa/cerca ganharam colisor (pela imagem)";
                    comColisao++;
                }
            }
            else if (tem)
            {
                foreach (Collider2D c in tm.GetComponents<Collider2D>()) paredes.Add(c);
            }

            Debug.Log("[Mapa] Tilemap '" + nome + "' | colisor: " + (tem ? "sim" : "nao") + acao
                      + " | imagens: " + AmostraSprites(tm, 8));
        }

        if (comColisao == 0 && colisaoCasasECercas)
            Debug.LogWarning("[Colisao] Nenhuma casa/cerca encontrada em Tilemaps pelo nome. Veja a lista [Mapa] acima e coloque uma palavra "
                             + "do nome do Tilemap (ou da imagem) em 'Palavras Colisao'.");
    }

    void CriarColisorTilemap(Tilemap tm)
    {
        GameObject go = tm.gameObject;
        TilemapCollider2D tc = go.GetComponent<TilemapCollider2D>();
        if (tc == null) tc = go.AddComponent<TilemapCollider2D>();
        paredes.Add(tc);
        if (!mesclarColisores) return;

        Rigidbody2D rb = go.GetComponent<Rigidbody2D>();
        if (rb == null) rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Static;

        tc.compositeOperation = Collider2D.CompositeOperation.Merge;
        CompositeCollider2D cc = go.GetComponent<CompositeCollider2D>();
        if (cc == null) cc = go.AddComponent<CompositeCollider2D>();
        paredes.Add(cc);
    }

    // casas, cercas e muros que sao objetos soltos (sprites): ganham um colisor na base
    void ConfigurarColisaoSoltos()
    {
        if (!colisaoCasasECercas) return;

        int criados = 0, jaTinham = 0;
        SpriteRenderer[] todos = FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None);
        foreach (SpriteRenderer sr in todos)
        {
            GameObject go = sr.gameObject;
            if (go == jogador || go.transform.IsChildOf(jt)) continue;
            string n = go.name;
            if (n.StartsWith("Zombie") || n.StartsWith("Helicoptero") || n.StartsWith("Player")) continue;

            string spNome = sr.sprite != null ? sr.sprite.name.ToLower() : "";

            // vegetacao nao bloqueia
            if (!arvoresBloqueiam)
            {
                if (EhNomeVegetacao(go.transform, 3)) continue;
                if (detectarPelaImagem && NomeVegTexto(spNome)) continue;
            }

            bool casa = EhNomeColisao(go.transform, 3) || (detectarPelaImagem && NomeColTexto(spNome));
            if (!casa) continue;

            Collider2D ex = go.GetComponent<Collider2D>();
            if (ex != null)
            {
                paredes.Add(ex);
                jaTinham++;
                continue;
            }
            if (sr.sprite == null) continue;

            Bounds b = sr.sprite.bounds;
            BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
            float hh = Mathf.Max(0.05f, b.size.y * alturaColisorObjetos);
            bc.size = new Vector2(Mathf.Max(0.05f, b.size.x * 0.95f), hh);
            bc.offset = new Vector2(b.center.x, b.min.y + hh * 0.5f);
            paredes.Add(bc);
            criados++;
        }

        Debug.Log("[Colisao] Objetos soltos: " + criados + " colisor(es) criado(s), " + jaTinham + " ja tinham colisor.");
    }

    // desliga os colisores de uma arvore solta (inclusive os que estao no objeto pai)
    void DesligarColisoresVegetacao(Transform t)
    {
        Transform raiz = t;
        for (int i = 0; i < 2; i++)
        {
            Transform p = raiz.parent;
            if (p == null) break;
            if (!NomeVegTexto(p.name.ToLower())) break;
            raiz = p;
        }
        if (jt != null && jt.IsChildOf(raiz)) raiz = t;   // nunca mexe no colisor do jogador

        foreach (Collider2D c in raiz.GetComponentsInChildren<Collider2D>(true))
        {
            if (jt != null && c.transform.IsChildOf(jt)) continue;
            c.enabled = false;
        }
    }

    // arvores e arbustos que sao objetos soltos (sprites): sem colisor, com parallax e profundidade
    void ConfigurarVegetacaoSolta()
    {
        vegetacao.Clear();
        bool atravessar = !arvoresBloqueiam;
        if (!atravessar && !ativarParallax) return;

        int soltos = 0;
        SpriteRenderer[] todos = FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None);
        foreach (SpriteRenderer sr in todos)
        {
            GameObject go = sr.gameObject;
            if (go == jogador || go.transform.IsChildOf(jt)) continue;
            string n = go.name;
            if (n.StartsWith("Zombie") || n.StartsWith("Helicoptero") || n.StartsWith("Player")) continue;

            bool porNome = EhNomeVegetacao(go.transform, 3);
            bool porImagem = detectarPelaImagem && sr.sprite != null && NomeVegTexto(sr.sprite.name.ToLower());
            if (!porNome && !porImagem) continue;

            if (atravessar) DesligarColisoresVegetacao(go.transform);

            if (ativarParallax)
            {
                ObjVegetacao o = new ObjVegetacao();
                o.t = go.transform;
                o.sr = sr;
                o.basePos = go.transform.position;
                o.pe = sr.bounds.min.y;
                o.ordemAtras = Mathf.Min(sr.sortingOrder, 4);
                o.corBase = sr.color;
                vegetacao.Add(o);
            }
            soltos++;
        }

        // colisores soltos com nome de arvore (sem imagem no mesmo objeto)
        int colisores = 0;
        if (atravessar)
        {
            foreach (Collider2D c in FindObjectsByType<Collider2D>(FindObjectsSortMode.None))
            {
                if (c == null || !c.enabled) continue;
                GameObject g = c.gameObject;
                if (g == jogador || g.transform.IsChildOf(jt)) continue;
                if (g.name.StartsWith("Zombie") || g.name.StartsWith("Helicoptero")) continue;
                if (c.GetComponent<Tilemap>() != null) continue;
                if (!EhNomeVegetacao(g.transform, 2)) continue;
                c.enabled = false;
                colisores++;
            }
        }

        Debug.Log("[Arvores] " + soltos + " objeto(s) solto(s), " + colisores + " colisor(es) extra(s) removido(s), "
                  + copas.Count + " tilemap(s) de copas.");
    }

    int CountHorda()
    {
        int n = 0;
        foreach (Zumbi z in zumbis) if (z.horda && !z.morto) n++;
        return n;
    }

    void AplicarHeroi(int escolha)
    {
        SheetsHeroi h = escolha == 0 ? capita : capitao;
        if (h == null) h = new SheetsHeroi();
        sParado = Fatiar(h.parado);
        sCorrendo = Fatiar(h.correndo);
        sAtirando = Fatiar(h.atirando);
        sMorrendo = Fatiar(h.morrendo);
        sCorpo1 = Fatiar(h.corpoACorpo1);
        sCorpo2 = Fatiar(h.corpoACorpo2);
        Sprite s = Quadro(sParado, 0, 0f, 12f, true);
        if (s != null) jsr.sprite = s;
    }

    string NomeHeroi()
    {
        return heroiEscolhido == 0 ? "Capitã Silva" : "Capitão Silva";
    }

    void Comecar()
    {
        AplicarHeroi(heroiEscolhido);

        vida = vidaMaxima;
        municao = municaoInicial;
        pontos = 0;
        abates = 0;
        tempoRestante = tempoLimite;
        helicopteroLiberado = false;
        jogadorMorto = false;
        tMorteJogador = 0f;
        tEmergencia = 0f;
        tCorpo = 0f;
        tAtirando = 0f;
        tPreso = 0f;
        linhaMissao = linhaMissaoLigadaNoInicio;
        avisoHorda = false;
        avisoSemMunicao = false;
        ondaFeita = new bool[ondasX.Length];

        // se o jogador comecou dentro de um obstaculo, tira de la
        for (int i = 0; i < 5; i++) Desencalhar();
        posInicial = jt.position;

        // a rota ate o helicoptero e calculada daqui a pouco (os colisores novos precisam existir na fisica)
        rota.Clear();
        rotaPronta = false;
        naBordaRota = false;
        tAvisoRota = 0f;
        tRotaPendente = limitarTrajetoria ? 0.3f : 0f;

        // suprimentos iniciais perto do inicio
        Vector2 p = jt.position;
        ColocarItemPerto(0, p + new Vector2(2.5f, 1.2f));
        ColocarItemPerto(1, p + new Vector2(3.5f, -1.5f));
        ColocarItemPerto(0, p + new Vector2(-1.5f, 2.5f));

        // primeiro grupo de infectados
        SpawnOnda(3);

        Mensagem("Atravesse a zona rural, derrote a horda e chegue ao helicóptero!", 5f);

        if (usarCutscenes) IniciarCutscene(CenaAbertura(), Estado.Jogando, false);
        else estado = Estado.Jogando;
    }

    // ------------------------------------------------------------ UPDATE

    void Update()
    {
        float dt = Time.deltaTime;

        if (tRotaPendente > 0f)
        {
            tRotaPendente -= dt;
            if (tRotaPendente <= 0f) CalcularRota();
        }
        if (tAvisoRota > 0f) tAvisoRota -= dt;

        // Q: mostra/esconde a linha da missao ate o destino
        if (estado == Estado.Jogando && Input.GetKeyDown(KeyCode.Q)) linhaMissao = !linhaMissao;

        // F5/F6/F7/F9: gravar o percurso da missao andando pelo mapa
        if (estado == Estado.Jogando && permitirGravarRota) ControlarGravacaoRota();

        // F3: liga/desliga a trajetoria na hora (para testar se e ela que segura o personagem)
        if (estado == Estado.Jogando && Input.GetKeyDown(KeyCode.F3))
        {
            limitarTrajetoria = !limitarTrajetoria;
            if (limitarTrajetoria) { tRotaPendente = 0.05f; Mensagem("Trajetória LIGADA (F3)", 2f); }
            else { rota.Clear(); rotaPronta = false; naBordaRota = false; Mensagem("Trajetória DESLIGADA (F3)", 2f); }
        }

        if (estado == Estado.Titulo || estado == Estado.Selecao)
        {
            AnimaMenu(dt);
            EntradaMenu();
            return;
        }

        if (estado == Estado.Cutscene)
        {
            AtualizarCutscene(dt);
        }
        else if (estado == Estado.Jogando)
        {
            tempoRestante -= dt;
            if (tempoRestante <= 0f)
            {
                tempoRestante = 0f;
                Terminar(false, "O tempo esgotou antes da evacuação.");
            }

            if (estado == Estado.Jogando)
            {
                LerEntrada();
                Disparos(dt);
                VerificarOndas();
                VerificarAvisos();
                EmergenciaDeMunicao(dt);
                VerificarHelicoptero();

                if (naBordaRota && tAvisoRota <= 0f)
                {
                    tAvisoRota = 6f;
                    Mensagem("Por aí não dá! Siga o caminho até o helicóptero.", 2.5f);
                }
            }
        }
        else
        {
            entrada = Vector2.zero;
            if (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                Reiniciar();
        }

        AnimarJogador(dt);
        AtualizarZumbis(dt);
        AtualizarBalas(dt);
        AtualizarItens(dt);
        AtualizarParticulas(dt);
        AtualizarClarao(dt);

        if (tMsg > 0f) tMsg -= dt;
        if (tFlashJogador > 0f) tFlashJogador -= dt;
    }

    void FixedUpdate()
    {
        bool jogando = estado == Estado.Jogando;

        if (jrb != null)
        {
            if (jogando) DetectarPreso(Time.fixedDeltaTime);

            Vector2 v = jogando ? entrada * velocidadeJogador : Vector2.zero;
            if (jogando && rotaPronta && !gravandoRota) v = LimitarNaRota(v);
            else naBordaRota = false;

            // velocidade em vez de MovePosition: o corpo desliza nas paredes e nao trava
            DefinirVelocidade(jrb, v);
            if (jogando) Desencalhar();
        }

        foreach (Zumbi z in zumbis)
        {
            if (z.morto || z.rb == null) continue;
            DefinirVelocidade(z.rb, jogando ? z.mover : Vector2.zero);
        }
    }

    static void DefinirVelocidade(Rigidbody2D rb, Vector2 v)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = v;
#else
        rb.velocity = v;
#endif
    }

    static Vector2 LerVelocidade(Rigidbody2D rb)
    {
#if UNITY_6000_0_OR_NEWER
        return rb.linearVelocity;
#else
        return rb.velocity;
#endif
    }

    // se o colisor do jogador estiver enterrado em algum obstaculo, empurra para fora
    void Desencalhar()
    {
        if (jcol == null || jrb == null || !jcol.enabled) return;

        Bounds b = jcol.bounds;
        float raio = Mathf.Max(b.extents.x, b.extents.y) + 0.02f;
        Collider2D[] cs = Physics2D.OverlapCircleAll(b.center, raio);
        foreach (Collider2D c in cs)
        {
            if (c == null || c == jcol || c.isTrigger || !c.enabled) continue;
            if (porCollider.ContainsKey(c)) continue;            // zumbis nao contam
            if (c.attachedRigidbody == jrb) continue;

            ColliderDistance2D d = jcol.Distance(c);
            if (d.isOverlapped) jrb.position += d.pointA - d.pointB;
        }
    }

    // o jogador esta apertando uma direcao mas quase nao anda? Entao algo esta segurando ele.
    void DetectarPreso(float dt)
    {
        if (jcol == null || !jcol.enabled) return;

        if (entrada.sqrMagnitude < 0.25f) { tPreso = 0f; tParado = 0f; return; }

        float v = LerVelocidade(jrb).magnitude;
        if (v > velocidadeJogador * 0.3f) { tPreso = 0f; tParado = 0f; return; }

        // diagnostico: apertando uma direcao e parado ha mais de 0.8s -> diz o que esta segurando
        tParado += dt;
        if (tParado > 0.8f && tAvisoParado <= 0f)
        {
            tAvisoParado = 4f;
            Diagnosticar();
        }
        if (tAvisoParado > 0f) tAvisoParado -= dt;

        if (naBordaRota) { tPreso = 0f; return; }   // quem segura e a borda da trajetoria, nao um obstaculo

        tPreso += dt;
        if (tPreso < 0.3f) return;
        tPreso = 0f;

        LiberarObstaculos();
    }

    // escreve no Console (e na tela) o que esta segurando o jogador
    void Diagnosticar()
    {
        if (naBordaRota)
        {
            Debug.LogWarning("[Preso] Quem segura e a BORDA DA TRAJETORIA (corredor de " + (meiaLarguraDoCaminho * 2f)
                             + " unidades). Aumente 'Meia Largura Do Caminho' ou aperte F3 para testar sem trajetoria.");
            return;
        }

        Bounds b = jcol.bounds;
        float raio = Mathf.Max(b.extents.x, b.extents.y) + 0.12f;
        Collider2D[] cs = Physics2D.OverlapCircleAll(b.center, raio);
        string nomes = "";
        foreach (Collider2D c in cs)
        {
            if (c == null || c == jcol || c.isTrigger || !c.enabled) continue;
            if (porCollider.ContainsKey(c) || c.attachedRigidbody == jrb) continue;
            if (liberados.Contains(c)) continue;
            nomes += "'" + c.name + "'" + (c.transform.parent != null ? " (pai '" + c.transform.parent.name + "')" : "") + "  ";
        }

        if (nomes.Length > 0)
        {
            Debug.LogWarning("[Preso] Colisores encostados no jogador: " + nomes
                             + "-> se for decoracao, coloque uma palavra do nome em 'Palavras Atravessar'; se for parede, em 'Palavras Colisao'.");
            Mensagem("Preso em: " + nomes.Trim(), 3f);
        }
        else
        {
            Debug.LogWarning("[Preso] Parado, mas nao achei nenhum colisor encostado (posicao " + jt.position + "). Aperte F3 para testar sem trajetoria.");
        }
    }

    void LiberarObstaculos()
    {
        Bounds b = jcol.bounds;
        float raio = Mathf.Max(b.extents.x, b.extents.y) + 0.1f;
        Collider2D[] cs = Physics2D.OverlapCircleAll(b.center, raio);
        foreach (Collider2D c in cs)
        {
            if (c == null || c == jcol || c.isTrigger || !c.enabled) continue;
            if (porCollider.ContainsKey(c) || c.attachedRigidbody == jrb) continue;
            if (liberados.Contains(c)) continue;
            if (paredes.Contains(c)) continue;   // casas e cercas nunca sao liberadas

            // tilemap: tira so os tiles de arvore perto do jogador
            Tilemap tm = c.GetComponent<Tilemap>();
            if (tm != null && !arvoresBloqueiam)
            {
                int n = RemoverColisaoTilesVegetacao(tm, false, b.center, 1.5f);
                if (n > 0)
                {
                    Debug.Log("[Preso] " + n + " tile(s) de arvore liberado(s) em '" + c.name + "'");
                    continue;
                }
            }

            bool arvore = !arvoresBloqueiam && EhNomeVegetacao(c.transform, 3);

            bool parede = EhNomeColisao(c.transform, 3);
            SpriteRenderer csr = c.GetComponent<SpriteRenderer>();
            if (!parede && detectarPelaImagem && csr != null && csr.sprite != null)
                parede = NomeColTexto(csr.sprite.name.ToLower());

            if (arvore || (liberarObstaculosDecorativos && !arvoresBloqueiam && !parede))
            {
                Physics2D.IgnoreCollision(jcol, c, true);
                liberados.Add(c);
                Debug.LogWarning("[Preso] Passagem liberada: '" + c.name + "' (pai: '"
                                 + (c.transform.parent != null ? c.transform.parent.name : "-")
                                 + "'). Se for uma parede de verdade, coloque uma palavra do nome dela em 'Palavras Colisao'.");
            }
        }
    }

    // ------------------------------------------------------------ TRAJETORIA ATE O HELICOPTERO

    bool Bloqueia(Collider2D c)
    {
        if (c == null || !c.enabled || c.isTrigger) return false;
        if (c == jcol) return false;
        if (porCollider.ContainsKey(c)) return false;
        if (jrb != null && c.attachedRigidbody == jrb) return false;
        if (liberados.Contains(c)) return false;
        return true;
    }

    Vector2 CelMundo(int ix, int iy)
    {
        return rotaMin + new Vector2(ix, iy) * rotaCel;
    }

    bool CelLivre(int ix, int iy)
    {
        if (ix < 0 || iy < 0 || ix >= rotaNx || iy >= rotaNy) return false;
        int i = iy * rotaNx + ix;
        if (rotaEstado[i] == 0)
        {
            bool livre = true;
            int n = Physics2D.OverlapCircle(CelMundo(ix, iy), raioColisorJogador + 0.12f, filtroRota, bufferRota);
            for (int k = 0; k < n && k < bufferRota.Length; k++)
            {
                if (Bloqueia(bufferRota[k])) { livre = false; break; }
            }
            rotaEstado[i] = (byte)(livre ? 1 : 2);
        }
        return rotaEstado[i] == 1;
    }

    bool CelPerto(int ix, int iy)
    {
        int i = iy * rotaNx + ix;
        if (rotaPerto[i] == 0)
        {
            bool perto = false;
            int n = Physics2D.OverlapCircle(CelMundo(ix, iy), 0.9f, filtroRota, bufferRota);
            for (int k = 0; k < n && k < bufferRota.Length; k++)
            {
                if (Bloqueia(bufferRota[k])) { perto = true; break; }
            }
            rotaPerto[i] = (byte)(perto ? 2 : 1);
        }
        return rotaPerto[i] == 2;
    }

    // acha a celula livre mais proxima de um ponto do mundo
    bool AcharCelula(Vector2 p, out int cx, out int cy)
    {
        int bx = Mathf.Clamp(Mathf.RoundToInt((p.x - rotaMin.x) / rotaCel), 0, rotaNx - 1);
        int by = Mathf.Clamp(Mathf.RoundToInt((p.y - rotaMin.y) / rotaCel), 0, rotaNy - 1);
        cx = bx;
        cy = by;
        if (CelLivre(bx, by)) return true;

        for (int r = 1; r <= 10; r++)
        {
            for (int dx = -r; dx <= r; dx++)
            {
                for (int dy = -r; dy <= r; dy++)
                {
                    if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != r) continue;
                    if (CelLivre(bx + dx, by + dy))
                    {
                        cx = bx + dx;
                        cy = by + dy;
                        return true;
                    }
                }
            }
        }
        return false;
    }

    // A*: menor caminho entre duas celulas, evitando obstaculos e preferindo longe deles
    List<int> AEstrela(int s, int g)
    {
        int n = rotaNx * rotaNy;
        float[] gs = new float[n];
        int[] vem = new int[n];
        bool[] fechado = new bool[n];
        for (int i = 0; i < n; i++) { gs[i] = float.MaxValue; vem[i] = -1; }

        int gx = g % rotaNx, gy = g / rotaNx;
        SortedSet<(float f, int i)> aberto = new SortedSet<(float f, int i)>();
        gs[s] = 0f;
        aberto.Add((Mathf.Sqrt((s % rotaNx - gx) * (s % rotaNx - gx) + (s / rotaNx - gy) * (s / rotaNx - gy)), s));

        int[] ddx = { 1, -1, 0, 0, 1, 1, -1, -1 };
        int[] ddy = { 0, 0, 1, -1, 1, -1, 1, -1 };

        while (aberto.Count > 0)
        {
            (float f, int i) topo = aberto.Min;
            aberto.Remove(topo);
            int cur = topo.i;
            if (fechado[cur]) continue;
            if (cur == g)
            {
                List<int> caminho = new List<int>();
                int at = g;
                while (at != -1) { caminho.Add(at); at = vem[at]; }
                caminho.Reverse();
                return caminho;
            }
            fechado[cur] = true;

            int cx = cur % rotaNx, cy = cur / rotaNx;
            for (int k = 0; k < 8; k++)
            {
                int nx = cx + ddx[k], ny = cy + ddy[k];
                if (!CelLivre(nx, ny)) continue;
                if (k >= 4 && (!CelLivre(cx + ddx[k], cy) || !CelLivre(cx, cy + ddy[k]))) continue;   // nao corta quinas

                int ni = ny * rotaNx + nx;
                if (fechado[ni]) continue;

                float passo = (k >= 4 ? 1.4142f : 1f) * (1f + (CelPerto(nx, ny) ? 1.5f : 0f));
                float ng = gs[cur] + passo;
                if (ng < gs[ni])
                {
                    gs[ni] = ng;
                    vem[ni] = cur;
                    float h = Mathf.Sqrt((nx - gx) * (nx - gx) + (ny - gy) * (ny - gy));
                    aberto.Add((ng + h, ni));
                }
            }
        }
        return null;
    }

    void CalcularRota()
    {
        rota.Clear();
        rotaPronta = false;
        if (!limitarTrajetoria || helicoptero == null || jt == null) return;

        Physics2D.SyncTransforms();

        // pontos por onde a rota passa: inicio -> (pontos opcionais) -> helicoptero
        List<Vector2> pts = new List<Vector2>();
        pts.Add(posInicial);                       // a rota sempre parte do INICIO do jogo
        pts.AddRange(PontosDoPercurso());          // curvas do percurso desenhado por voce
        pts.Add(helicoptero.position);

        Bounds area;
        if (temLimites) area = limites;
        else
        {
            area = new Bounds(pts[0], Vector3.zero);
            foreach (Vector2 q in pts) area.Encapsulate(q);
            area.Expand(20f);
        }
        foreach (Vector2 q in pts) area.Encapsulate(q);
        area.Expand(2f);

        float cel = Mathf.Max(0.25f, tamanhoCelulaRota);
        int nx, ny;
        while (true)
        {
            nx = Mathf.CeilToInt(area.size.x / cel) + 1;
            ny = Mathf.CeilToInt(area.size.y / cel) + 1;
            if ((long)nx * ny <= 90000L) break;
            cel *= 1.25f;
        }
        rotaMin = new Vector2(area.min.x, area.min.y);
        rotaCel = cel;
        rotaNx = nx;
        rotaNy = ny;
        rotaEstado = new byte[nx * ny];
        rotaPerto = new byte[nx * ny];

        filtroRota = new ContactFilter2D();
        filtroRota.useTriggers = false;

        List<Vector2> resultado = new List<Vector2>();
        resultado.Add(pts[0]);

        for (int i = 0; i < pts.Count - 1; i++)
        {
            int sx, sy, gx, gy;
            if (!AcharCelula(pts[i], out sx, out sy) || !AcharCelula(pts[i + 1], out gx, out gy))
            {
                Debug.LogWarning("[Rota] Nao achei um ponto livre perto de um dos pontos da rota. Trajetoria desligada.");
                return;
            }

            List<int> caminho = AEstrela(sy * nx + sx, gy * nx + gx);
            if (caminho == null)
            {
                Debug.LogWarning("[Rota] Nao existe caminho livre ate o helicoptero (talvez as colisoes fechem a passagem). Trajetoria desligada.");
                return;
            }

            for (int k = 0; k < caminho.Count; k += 2)
                resultado.Add(CelMundo(caminho[k] % nx, caminho[k] / nx));
            resultado.Add(CelMundo(caminho[caminho.Count - 1] % nx, caminho[caminho.Count - 1] / nx));
            resultado.Add(pts[i + 1]);
        }

        rota.AddRange(resultado);
        rotaPronta = rota.Count >= 2;
        Debug.Log("[Rota] Trajetoria ate o helicoptero pronta: " + rota.Count + " pontos, corredor de " + (meiaLarguraDoCaminho * 2f) + " unidades.");
    }

    Vector2 PontoNaRota(Vector2 p)
    {
        float melhor = float.MaxValue;
        Vector2 res = p;
        for (int i = 0; i < rota.Count - 1; i++)
        {
            Vector2 a = rota[i];
            Vector2 ab = rota[i + 1] - a;
            float l2 = ab.sqrMagnitude;
            float t = l2 > 0.0001f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / l2) : 0f;
            Vector2 q = a + ab * t;
            float d = (p - q).sqrMagnitude;
            if (d < melhor) { melhor = d; res = q; }
        }
        return res;
    }

    // mantem o jogador dentro do corredor em volta da rota (nao da para cortar caminho)
    Vector2 LimitarNaRota(Vector2 v)
    {
        naBordaRota = false;

        Vector2 p = jrb.position;
        Vector2 n = PontoNaRota(p);
        Vector2 d = p - n;
        float dist = d.magnitude;
        if (dist < meiaLarguraDoCaminho - 0.05f) return v;

        Vector2 fora = dist > 0.0001f ? d / dist : Vector2.zero;
        if (dist > meiaLarguraDoCaminho) jrb.position = n + fora * meiaLarguraDoCaminho;

        float f = Vector2.Dot(v, fora);
        if (f > 0f)
        {
            v -= fora * f;   // tira so a parte do movimento que sai do corredor: desliza pela borda
            naBordaRota = entrada.sqrMagnitude > 0.25f && f > velocidadeJogador * 0.3f;
        }
        return v;
    }

    void OnDrawGizmos()
    {
        if (mostrarRotaNoEditor && pontosManuais != null && pontosManuais.Length > 0)
        {
            Gizmos.color = Color.cyan;
            for (int i = 0; i < pontosManuais.Length; i++)
            {
                Gizmos.DrawWireSphere(pontosManuais[i], 0.6f);
                if (i > 0) Gizmos.DrawLine(pontosManuais[i - 1], pontosManuais[i]);
            }
        }
        if (!mostrarRotaNoEditor || rota == null || rota.Count < 2) return;
        Gizmos.color = Color.yellow;
        for (int i = 0; i < rota.Count - 1; i++)
            Gizmos.DrawLine(rota[i], rota[i + 1]);
        Gizmos.color = new Color(1f, 0.9f, 0f, 0.25f);
        for (int i = 0; i < rota.Count; i += 3)
            Gizmos.DrawWireSphere(rota[i], meiaLarguraDoCaminho);
    }

    // ------------------------------------------------------------ CAMERA

    void LateUpdate()
    {
        if (cam == null || jt == null) return;

        Vector3 atual = cam.transform.position;
        Vector3 alvo = new Vector3(jt.position.x, jt.position.y, -10f);
        float k = 1f - Mathf.Exp(-suavidadeCamera * Time.deltaTime);
        Vector3 pos = Vector3.Lerp(atual, alvo, k);
        pos.z = -10f;

        if (limitarCamera && temLimites)
        {
            float hh = cam.orthographicSize;
            float hw = hh * cam.aspect;
            if (limites.size.x <= hw * 2f) pos.x = limites.center.x;
            else pos.x = Mathf.Clamp(pos.x, limites.min.x + hw, limites.max.x - hw);
            if (limites.size.y <= hh * 2f) pos.y = limites.center.y;
            else pos.y = Mathf.Clamp(pos.y, limites.min.y + hh, limites.max.y - hh);
        }

        if (tShake > 0f)
        {
            tShake -= Time.deltaTime;
            Vector2 r = Random.insideUnitCircle * 0.12f;
            pos.x += r.x;
            pos.y += r.y;
        }

        cam.transform.position = pos;

        AtualizarVegetacao(Time.deltaTime);
    }

    // parallax e profundidade das arvores
    void AtualizarVegetacao(float dt)
    {
        if (!ativarParallax || jt == null) return;

        Vector2 pc = cam.transform.position;
        Vector2 pj = jt.position;
        float vel = 5f * dt;

        // objetos soltos: deslocamento proporcional a distancia da camera + ordem de desenho pelo Y
        foreach (ObjVegetacao o in vegetacao)
        {
            if (o.t == null || o.sr == null) continue;

            Vector2 rel = (Vector2)o.basePos - pc;
            if (rel.sqrMagnitude > 400f) continue;   // longe da camera: nao precisa atualizar

            o.t.position = o.basePos + (Vector3)(rel * intensidadeParallax);

            bool frente = pj.y > o.pe;               // objeto mais "perto" da tela que o jogador
            o.sr.sortingOrder = frente ? ordemCopas : o.ordemAtras;

            float alvoA = 1f;
            if (frente)
            {
                Bounds bb = o.sr.bounds;
                bb.Expand(0.2f);
                if (bb.Contains(new Vector3(pj.x, pj.y, bb.center.z))) alvoA = opacidadeSobCopa;
            }
            Color c = o.sr.color;
            c.a = Mathf.MoveTowards(c.a, alvoA * o.corBase.a, vel);
            o.sr.color = c;
        }

        // tilemaps de copas
        foreach (CopaTilemap ct in copas)
        {
            if (ct.tm == null) continue;

            // parallax: a camada inteira e ampliada em volta da camera (perspectiva)
            float k = intensidadeParallax;
            if (k > 0f)
            {
                Transform tt = ct.tm.transform;
                Vector2 np = pc + ((Vector2)ct.basePos - pc) * (1f + k);
                tt.position = new Vector3(np.x, np.y, ct.basePos.z);
                tt.localScale = ct.baseScale * (1f + k);
            }

            TransparenciaCopa(ct, pj, vel);
        }
    }

    // deixa transparentes SO os tiles de arvore que estao perto do jogador
    void TransparenciaCopa(CopaTilemap ct, Vector2 pj, float vel)
    {
        Tilemap tm = ct.tm;
        Vector3 cs = tm.cellSize;
        Vector3 ls = tm.transform.lossyScale;
        float cw = Mathf.Max(0.05f, Mathf.Abs(cs.x * ls.x));
        float chh = Mathf.Max(0.05f, Mathf.Abs(cs.y * ls.y));
        int rx = Mathf.CeilToInt(raioCopaMundo / cw) + 1;
        int ry = Mathf.CeilToInt(raioCopaMundo / chh) + 1;
        float r2 = raioCopaMundo * raioCopaMundo;

        Vector3Int cel = tm.WorldToCell(jt.position);
        alvoCopa.Clear();
        for (int dx = -rx; dx <= rx; dx++)
        {
            for (int dy = -ry; dy <= ry; dy++)
            {
                Vector3Int c = new Vector3Int(cel.x + dx, cel.y + dy, cel.z);
                if (!tm.HasTile(c)) continue;
                Vector3 w = tm.GetCellCenterWorld(c);
                if (((Vector2)w - pj).sqrMagnitude <= r2) alvoCopa.Add(c);
            }
        }

        foreach (Vector3Int c in alvoCopa)
            if (!ct.alfa.ContainsKey(c)) ct.alfa[c] = 1f;

        chavesCopa.Clear();
        foreach (Vector3Int c in ct.alfa.Keys) chavesCopa.Add(c);

        foreach (Vector3Int c in chavesCopa)
        {
            bool sob = alvoCopa.Contains(c);
            float a = Mathf.MoveTowards(ct.alfa[c], sob ? opacidadeSobCopa : 1f, vel);

            tm.SetTileFlags(c, TileFlags.None);
            tm.SetColor(c, new Color(1f, 1f, 1f, a));

            if (!sob && a >= 0.999f) ct.alfa.Remove(c);
            else ct.alfa[c] = a;
        }
    }

    void CalcularLimites()
    {
        temLimites = false;
        foreach (Tilemap tm in FindObjectsByType<Tilemap>(FindObjectsSortMode.None))
        {
            Bounds lb = tm.localBounds;
            if (lb.size.x <= 0f || lb.size.y <= 0f) continue;
            Vector3 a = tm.transform.TransformPoint(lb.min);
            Vector3 b = tm.transform.TransformPoint(lb.max);
            Bounds wb = new Bounds(a, Vector3.zero);
            wb.Encapsulate(b);
            if (!temLimites) { limites = wb; temLimites = true; }
            else limites.Encapsulate(wb);
        }

        if (temLimites)
        {
            limites.Encapsulate(jt.position);
            if (helicoptero != null) limites.Encapsulate(helicoptero.position + new Vector3(3f, 3f, 0f));
            limites.Expand(1f);
        }
    }

    // ------------------------------------------------------------ MENU

    void EntradaMenu()
    {
        bool enter = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
        bool esc = Input.GetKeyDown(KeyCode.Escape);

        if (estado == Estado.Titulo)
        {
            if (mostrarInfo)
            {
                if (esc || enter || Input.GetKeyDown(KeyCode.I)) mostrarInfo = false;
                return;
            }
            if (enter) estado = Estado.Selecao;
            if (Input.GetKeyDown(KeyCode.I)) mostrarInfo = true;
        }
        else if (estado == Estado.Selecao)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1)) EscolherHeroi(0);
            if (Input.GetKeyDown(KeyCode.Alpha2)) EscolherHeroi(1);
            if (Input.GetKeyDown(KeyCode.LeftArrow)) EscolherHeroi(0);
            if (Input.GetKeyDown(KeyCode.RightArrow)) EscolherHeroi(1);
            if (enter) Comecar();
            if (esc) estado = Estado.Titulo;
        }
    }

    void EscolherHeroi(int i)
    {
        heroiEscolhido = i;
        AplicarHeroi(i);
    }

    void AnimaMenu(float dt)
    {
        jAnim += dt;
        Sprite s = Quadro(sParado, 2, jAnim, 12f, true);
        if (s != null) jsr.sprite = s;
        AtualizarZumbis(dt);
    }

    void Reiniciar()
    {
        Scene cena = SceneManager.GetActiveScene();
        if (cena.buildIndex < 0)
        {
            Debug.LogError("Adicione a cena em File > Build Profiles > Scene List (Add Open Scenes) para poder reiniciar.");
            return;
        }
        pularMenu = true;
        SceneManager.LoadScene(cena.buildIndex);
    }

    // ------------------------------------------------------------ CUTSCENES

    Fala[] CenaAbertura()
    {
        string n = NomeHeroi();
        return new Fala[]
        {
            new Fala("NARRADOR", "Chapada Diamantina, noite. A infecção deixou as cidades e chegou à zona rural."),
            new Fala("RÁDIO", n + ", aqui é a base. O último helicóptero espera no abrigo, nas montanhas. Atravesse os campos e chegue ao ponto de evacuação."),
            new Fala(n, "Entendido. Vou abrir caminho."),
            new Fala("RÁDIO", "Poupe munição. Cada tiro conta.")
        };
    }

    Fala[] CenaHorda()
    {
        string n = NomeHeroi();
        return new Fala[]
        {
            new Fala("RÁDIO", "Estou vendo dezenas de infectados entre você e o helicóptero."),
            new Fala(n, "É a horda final. Não existe outro caminho."),
            new Fala("RÁDIO", "Elimine todos e corra para o helicóptero. Boa sorte.")
        };
    }

    Fala[] CenaSemMunicao()
    {
        string n = NomeHeroi();
        return new Fala[]
        {
            new Fala(n, "Sem balas! Vai ser no corpo a corpo."),
            new Fala("DICA", "Sem munição, o ataque corpo a corpo é automático: clique, Espaço ou J. Também funciona com o botão direito ou K.")
        };
    }

    Fala[] CenaFim(bool vitoria)
    {
        string n = NomeHeroi();
        if (vitoria)
        {
            return new Fala[]
            {
                new Fala("NARRADOR", "O último infectado cai. O helicóptero pousa em meio à poeira da Chapada."),
                new Fala(n, "Chegamos. Vamos sair daqui."),
                new Fala("RÁDIO", "Evacuação confirmada. Missão cumprida, " + n + ".")
            };
        }
        if (jogadorMorto)
        {
            return new Fala[]
            {
                new Fala("NARRADOR", "A visão escurece. O barulho dos infectados se afasta."),
                new Fala("RÁDIO", "...Silva? Responda... Silva?"),
                new Fala("NARRADOR", "O rádio fica em silêncio.")
            };
        }
        return new Fala[]
        {
            new Fala("RÁDIO", "O tempo acabou. Não podemos esperar mais."),
            new Fala("NARRADOR", "O helicóptero decola sem ninguém a bordo.")
        };
    }

    void IniciarCutscene(Fala[] falas, Estado destino, bool escura)
    {
        cenaAtual = falas;
        idxFala = 0;
        tFala = 0f;
        tCena = 0f;
        destinoCena = destino;
        cenaEscura = escura;
        entrada = Vector2.zero;
        tAtirando = 0f;
        tCorpo = 0f;
        estado = Estado.Cutscene;
    }

    void AtualizarCutscene(float dt)
    {
        entrada = Vector2.zero;
        if (cenaAtual == null || cenaAtual.Length == 0)
        {
            EncerrarCutscene();
            return;
        }

        tCena += dt;
        tFala += dt;
        if (tCena < 0.3f) return;   // evita pular sem querer (clique do tiro, por exemplo)

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            EncerrarCutscene();
            return;
        }

        bool avanca = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)
                      || Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0);
        if (!avanca) return;

        int total = cenaAtual[idxFala].texto.Length;
        if (tFala * velTexto < total)
        {
            tFala = total / velTexto + 0.01f;   // mostra o texto inteiro
        }
        else
        {
            idxFala++;
            tFala = 0f;
            if (idxFala >= cenaAtual.Length) EncerrarCutscene();
        }
    }

    void EncerrarCutscene()
    {
        cenaAtual = null;
        estado = destinoCena;
        tTiro = 0.3f;
    }

    void VerificarAvisos()
    {
        if (!usarCutscenes || avisoHorda) return;

        float melhor = float.MaxValue;
        foreach (Zumbi z in zumbis)
        {
            if (!z.horda || z.morto || z.t == null) continue;
            float d = Vector2.Distance(z.t.position, jt.position);
            if (d < melhor) melhor = d;
        }

        if (melhor < raioAvisoHorda)
        {
            avisoHorda = true;
            IniciarCutscene(CenaHorda(), Estado.Jogando, false);
        }
    }

    // ------------------------------------------------------------ JOGADOR

    void LerEntrada()
    {
        float h = 0f, v = 0f;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) h -= 1f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) h += 1f;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) v += 1f;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) v -= 1f;
        entrada = new Vector2(h, v);
        if (entrada.sqrMagnitude > 1f) entrada.Normalize();

        // mira com o mouse
        Vector3 m = cam.ScreenToWorldPoint(Input.mousePosition);
        Vector2 d = new Vector2(m.x, m.y) - (Vector2)jt.position;
        if (d.sqrMagnitude > 0.01f) mira = d.normalized;
        jdir = Direcao(mira);
    }

    void Disparos(float dt)
    {
        tTiro -= dt;
        if (tAtirando > 0f) tAtirando -= dt;
        if (tCorpo > 0f) tCorpo -= dt;

        Vector2 mg = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
        bool sobreMissao = rectMissao.width > 0f && rectMissao.Contains(mg);   // clicar no quadro MISSAO nao atira
        bool quer = (Input.GetMouseButton(0) && !sobreMissao) || Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.J);
        bool golpe = (Input.GetMouseButton(1) && !sobreMissao) || Input.GetKey(KeyCode.K);
        if (tTiro > 0f) return;

        // golpe manual, ou automatico quando a municao acabou
        if (golpe || (quer && municao <= 0))
        {
            Golpear();
            return;
        }

        if (!quer) return;

        tTiro = cadenciaTiro;
        municao--;
        tAtirando = 0.3f;
        tClarao = 0.12f;

        GameObject go = new GameObject("Bala");
        go.transform.position = jt.position + (Vector3)(mira * 0.45f);
        go.transform.localScale = Vector3.one * escalaBala;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Circulo();
        sr.color = new Color(1f, 0.9f, 0.3f);
        sr.sortingOrder = 7;

        Bala b = new Bala();
        b.t = go.transform;
        b.dir = mira;
        balas.Add(b);

        // acabou a municao: cutscene curta (so da primeira vez)
        if (municao <= 0 && !avisoSemMunicao)
        {
            avisoSemMunicao = true;
            if (usarCutscenes) IniciarCutscene(CenaSemMunicao(), Estado.Jogando, false);
            else Mensagem("Sem munição! Corpo a corpo: clique, Espaço ou J.", 3f);
        }
    }

    // ataque corpo a corpo (Attack3 e Attack4 alternados)
    void Golpear()
    {
        tTiro = cadenciaCorpo;
        tCorpo = duracaoCorpo;
        tAtirando = 0f;

        golpeAlternado = !golpeAlternado;
        sCorpoAtual = golpeAlternado ? sCorpo2 : sCorpo1;
        if (sCorpoAtual == null) sCorpoAtual = golpeAlternado ? sCorpo1 : sCorpo2;
        if (sCorpoAtual == null) sCorpoAtual = sAtirando;   // sem imagens de corpo a corpo: usa a de tiro

        Vector2 origem = jt.position;
        foreach (Zumbi z in zumbis)
        {
            if (z.morto || z.t == null) continue;
            Vector2 d = (Vector2)z.t.position - origem;
            float dist = d.magnitude;
            if (dist > alcanceCorpo) continue;
            if (dist > 0.01f && Vector2.Dot(d / dist, mira) < 0.2f) continue;   // so na frente
            DanoZumbi(z, danoCorpo);
        }

        Burst(origem + mira * 0.6f, new Color(1f, 1f, 1f), 4, 2f);
    }

    void AnimarJogador(float dt)
    {
        if (jsr == null) return;

        jAnim += dt;
        Sprite s = null;

        if (jogadorMorto)
        {
            tMorteJogador += dt;
            s = Quadro(sMorrendo, jdir, tMorteJogador, 14f, false);
        }
        else if (estado == Estado.Titulo || estado == Estado.Selecao)
        {
            return;
        }
        else if (tCorpo > 0f && sCorpoAtual != null)
        {
            s = Quadro(sCorpoAtual, jdir, duracaoCorpo - tCorpo, 30f, false);
        }
        else if (tAtirando > 0f)
        {
            s = Quadro(sAtirando, jdir, 0.3f - tAtirando, 30f, false);
        }
        else if (entrada != Vector2.zero)
        {
            s = Quadro(sCorrendo, jdir, jAnim, 14f, true);
        }
        else
        {
            s = Quadro(sParado, jdir, jAnim, 12f, true);
        }

        if (s != null) jsr.sprite = s;
        jsr.color = tFlashJogador > 0f ? new Color(1f, 0.4f, 0.4f) : Color.white;
    }

    void AtualizarClarao(float dt)
    {
        if (claraoGO == null) return;
        if (tClarao > 0f && sClarao != null)
        {
            tClarao -= dt;
            claraoGO.SetActive(true);
            claraoGO.transform.position = jt.position;
            claraoSR.sprite = Quadro(sClarao, jdir, 0.12f - tClarao, 125f, false);
        }
        else
        {
            claraoGO.SetActive(false);
        }
    }

    void DanoJogador(int d)
    {
        if (estado != Estado.Jogando) return;

        vida -= d;
        tFlashJogador = 0.2f;
        tShake = 0.15f;
        Burst(jt.position, new Color(0.8f, 0.05f, 0.05f), 8, 3f);

        if (vida <= 0)
        {
            vida = 0;
            jogadorMorto = true;
            tMorteJogador = 0f;
            Terminar(false, "Você foi derrotado pelos infectados.");
        }
    }

    // ------------------------------------------------------------ ZUMBIS

    void AdotarZumbi(GameObject go, int tipo, bool horda)
    {
        foreach (Animator an in go.GetComponentsInChildren<Animator>()) an.enabled = false;

        Zumbi z = new Zumbi();
        z.go = go;
        z.t = go.transform;
        z.tipo = tipo;
        z.vida = tipos[tipo].vida;
        z.horda = horda;
        z.dir = Random.Range(0, 8);
        z.anim = Random.value;

        z.sr = go.GetComponent<SpriteRenderer>();
        if (z.sr == null) z.sr = go.AddComponent<SpriteRenderer>();
        z.sr.sortingOrder = 5;

        z.rb = go.GetComponent<Rigidbody2D>();
        if (z.rb == null) z.rb = go.AddComponent<Rigidbody2D>();
        z.rb.bodyType = RigidbodyType2D.Dynamic;
        z.rb.gravityScale = 0f;
        z.rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        CircleCollider2D cc = go.GetComponent<CircleCollider2D>();
        if (cc == null) cc = go.AddComponent<CircleCollider2D>();
        cc.radius = raioCorpoZumbi;
        cc.offset = new Vector2(0f, -0.05f);
        cc.isTrigger = false;
        cc.sharedMaterial = semAtrito;
        z.col = cc;

        go.transform.localScale = Vector3.one * tipos[tipo].escala;

        zumbis.Add(z);
        porCollider[cc] = z;

        // todos os colisores do zumbi (inclusive os que ja vieram no prefab/cena) contam como "zumbi"
        foreach (Collider2D c in go.GetComponentsInChildren<Collider2D>())
        {
            porCollider[c] = z;
            if (jogadorAtravessaZumbis && jcol != null) Physics2D.IgnoreCollision(jcol, c, true);
        }
    }

    Zumbi CriarZumbiExtra(int tipo, Vector2 pos)
    {
        GameObject go;
        if (prefabsZumbi != null && tipo < prefabsZumbi.Length && prefabsZumbi[tipo] != null)
        {
            go = Instantiate(prefabsZumbi[tipo], pos, Quaternion.identity);
        }
        else
        {
            go = new GameObject("Zumbi_" + tipos[tipo].nome);
            go.transform.position = pos;
        }
        AdotarZumbi(go, tipo, false);
        return zumbis[zumbis.Count - 1];
    }

    void AtualizarZumbis(float dt)
    {
        for (int i = zumbis.Count - 1; i >= 0; i--)
        {
            Zumbi z = zumbis[i];
            if (z.go == null)
            {
                zumbis.RemoveAt(i);
                continue;
            }

            SpritesTipo st = spritesTipos[z.tipo];
            TipoZumbi tp = tipos[z.tipo];
            z.anim += dt;

            // ---- morto: toca a animacao e some
            if (z.morto)
            {
                z.tMorte += dt;
                Sprite sm = Quadro(st.morrendo, z.dir, z.tMorte, 14f, false);
                if (sm != null) z.sr.sprite = sm;
                if (z.tMorte > 3f)
                {
                    Color c = z.sr.color;
                    c.a = Mathf.Clamp01(1f - (z.tMorte - 3f));
                    z.sr.color = c;
                }
                if (z.tMorte > 4f)
                {
                    Destroy(z.go);
                    zumbis.RemoveAt(i);
                }
                continue;
            }

            z.mover = Vector2.zero;
            int novoEstado = 0;

            if (estado == Estado.Jogando && !jogadorMorto)
            {
                Vector2 pz = z.t.position;
                Vector2 pj = jt.position;
                Vector2 para = pj - pz;
                float dist = para.magnitude;

                if (!z.acordado)
                {
                    float raio = z.horda ? raioAtivacaoHorda : raioVisao;
                    if (dist < raio) z.acordado = true;
                }

                if (z.tMachucado > 0f)
                {
                    z.tMachucado -= dt;
                    novoEstado = 3;
                }
                else if (z.acordado)
                {
                    if (dist > alcanceAtaque)
                    {
                        Vector2 d = para / Mathf.Max(dist, 0.001f);
                        z.mover = d * tp.velocidade * velocidadeZumbis;
                        z.dir = Direcao(d);
                        novoEstado = 1;
                    }
                    else
                    {
                        z.dir = Direcao(para);
                        novoEstado = 2;
                        z.tAtq -= dt;
                        if (z.tAtq <= 0f)
                        {
                            z.tAtq = intervaloAtaque;
                            DanoJogador(tp.danoAoJogador);
                        }
                    }
                }
            }

            if (novoEstado != 2) z.tAtq = Mathf.Max(z.tAtq, 0.35f);
            if (novoEstado != z.estado)
            {
                z.estado = novoEstado;
                z.anim = 0f;
            }

            Sprite s = null;
            switch (z.estado)
            {
                case 1:
                    s = Quadro(tp.usaCorrida && st.correndo != null ? st.correndo : st.andando, z.dir, z.anim, tp.usaCorrida ? 18f : 12f, true);
                    break;
                case 2:
                    s = Quadro(st.atacando, z.dir, z.anim, 15f, true);
                    break;
                case 3:
                    s = Quadro(st.machucado, z.dir, z.anim, 30f, false);
                    break;
                default:
                    s = Quadro(st.parado, z.dir, z.anim, 12f, true);
                    break;
            }
            if (s != null) z.sr.sprite = s;
            z.sr.color = z.tMachucado > 0f && st.machucado == null ? new Color(1f, 0.4f, 0.4f) : Color.white;
        }
    }

    void DanoZumbi(Zumbi z, int d)
    {
        z.vida -= d;
        z.tMachucado = 0.25f;
        z.acordado = true;
        Burst(z.t.position, new Color(0.7f, 0.05f, 0.05f), 5, 2.5f);

        if (z.vida <= 0) MatarZumbi(z);
    }

    void MatarZumbi(Zumbi z)
    {
        if (z.morto) return;

        z.morto = true;
        z.tMorte = 0f;
        z.mover = Vector2.zero;
        foreach (Collider2D c in z.go.GetComponentsInChildren<Collider2D>())
        {
            c.enabled = false;
            porCollider.Remove(c);
        }
        z.rb.simulated = false;
        z.sr.sortingOrder = 2;

        pontos += tipos[z.tipo].pontos;
        abates++;
        if (z.horda)
        {
            hordaRestante = CountHorda();
            if (hordaRestante == 0 && !helicopteroLiberado)
            {
                helicopteroLiberado = true;
                Mensagem("Horda eliminada! Corra para o helicóptero!", 5f);
            }
        }

        Burst(z.t.position, new Color(0.6f, 0f, 0f), 12, 3.5f);

        Vector2 p = z.t.position;
        if (Random.value < chanceMunicao) ColocarItemPerto(0, p);
        else if (Random.value < chanceKit) ColocarItemPerto(1, p);
    }

    int SortearTipo()
    {
        float r = Random.value;
        if (r < 0.55f) return 0;
        if (r < 0.85f) return 1;
        return 2;
    }

    void VerificarOndas()
    {
        if (ondaFeita == null) return;
        for (int i = 0; i < ondasX.Length; i++)
        {
            if (!ondaFeita[i] && jt.position.x >= ondasX[i])
            {
                ondaFeita[i] = true;
                SpawnOnda(zumbisPorOnda);
                Mensagem("Infectados à frente!", 2f);
            }
        }
    }

    void SpawnOnda(int n)
    {
        for (int i = 0; i < n; i++)
        {
            Vector2 pos;
            if (!AcharPosicaoNaFrente(out pos)) continue;
            Zumbi z = CriarZumbiExtra(SortearTipo(), pos);
            z.acordado = true;
        }
    }

    bool AcharPosicaoNaFrente(out Vector2 pos)
    {
        pos = Vector2.zero;
        for (int k = 0; k < 30; k++)
        {
            float ang = Random.Range(-70f, 70f) * Mathf.Deg2Rad;
            float dist = Random.Range(8f, 10.5f);
            Vector2 p = (Vector2)jt.position + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * dist;
            if (temLimites && !limites.Contains(new Vector3(p.x, p.y, limites.center.z))) continue;
            if (!PosicaoLivre(p)) continue;
            pos = p;
            return true;
        }
        return false;
    }

    bool PosicaoLivre(Vector2 p)
    {
        Collider2D[] cs = Physics2D.OverlapCircleAll(p, 0.35f);
        foreach (Collider2D c in cs)
            if (c != null && !c.isTrigger) return false;
        return true;
    }

    // ------------------------------------------------------------ BALAS

    void AtualizarBalas(float dt)
    {
        for (int i = balas.Count - 1; i >= 0; i--)
        {
            Bala b = balas[i];
            if (b.t == null) { balas.RemoveAt(i); continue; }

            float passo = velocidadeBala * dt;
            b.t.position += (Vector3)(b.dir * passo);
            b.dist += passo;

            bool acabou = b.dist > alcanceBala;
            if (!acabou)
            {
                Collider2D[] hits = Physics2D.OverlapCircleAll(b.t.position, 0.12f);
                foreach (Collider2D c in hits)
                {
                    if (c == null || c.isTrigger) continue;
                    if (liberados.Contains(c)) continue;   // arvore liberada nao para a bala

                    Zumbi z;
                    if (porCollider.TryGetValue(c, out z))
                    {
                        if (z.morto) continue;
                        DanoZumbi(z, danoBala);
                        acabou = true;
                        break;
                    }

                    if (c.attachedRigidbody == jrb) continue;
                    acabou = true;   // bateu em parede ou objeto
                    break;
                }
            }

            if (acabou)
            {
                Destroy(b.t.gameObject);
                balas.RemoveAt(i);
            }
        }
    }

    // ------------------------------------------------------------ SUPRIMENTOS

    void ColocarItemPerto(int tipo, Vector2 pos)
    {
        Vector2 p = pos;
        if (!PosicaoLivre(p))
        {
            bool achou = false;
            for (int k = 0; k < 12 && !achou; k++)
            {
                Vector2 q = pos + Random.insideUnitCircle * 1.2f;
                if (PosicaoLivre(q)) { p = q; achou = true; }
            }
        }

        GameObject go = new GameObject(tipo == 0 ? "Municao" : "KitMedico");
        go.transform.position = p;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = tipo == 0 ? (spriteMunicao != null ? spriteMunicao : MunicaoGerada())
                              : (spriteKit != null ? spriteKit : KitGerado());
        sr.sortingOrder = 3;
        go.transform.localScale = Vector3.one * (tipo == 0 ? tamanhoMunicao : tamanhoKit);

        Item it = new Item();
        it.t = go.transform;
        it.tipo = tipo;
        it.baseY = p.y;
        it.fase = Random.value * 6f;
        itens.Add(it);
    }

    void AtualizarItens(float dt)
    {
        for (int i = itens.Count - 1; i >= 0; i--)
        {
            Item it = itens[i];
            if (it.t == null) { itens.RemoveAt(i); continue; }

            it.fase += dt * 3f;
            Vector3 p = it.t.position;
            p.y = it.baseY + Mathf.Sin(it.fase) * 0.04f;
            it.t.position = p;

            if (estado != Estado.Jogando) continue;
            if (Vector2.Distance(p, jt.position) > 0.5f) continue;

            if (it.tipo == 0)
            {
                municao = Mathf.Min(municaoMaxima, municao + municaoPorPacote);
                Mensagem("+" + municaoPorPacote + " munição", 1.5f);
            }
            else
            {
                vida = Mathf.Min(vidaMaxima, vida + curaPorKit);
                Mensagem("+" + curaPorKit + " de vida", 1.5f);
            }
            pontos += 5;
            Burst(p, it.tipo == 0 ? new Color(1f, 0.85f, 0.2f) : new Color(0.3f, 1f, 0.4f), 6, 2f);
            Destroy(it.t.gameObject);
            itens.RemoveAt(i);
        }
    }

    void EmergenciaDeMunicao(float dt)
    {
        if (municao > 0) { tEmergencia = 0f; return; }

        bool temPacote = false;
        foreach (Item it in itens) if (it.tipo == 0) { temPacote = true; break; }
        if (temPacote) { tEmergencia = 0f; return; }

        tEmergencia += dt;
        if (tEmergencia > 3f)
        {
            tEmergencia = 0f;
            ColocarItemPerto(0, (Vector2)jt.position + Random.insideUnitCircle * 1.8f);
            Mensagem("Um suprimento de munição caiu perto de você!", 3f);
        }
    }

    // ------------------------------------------------------------ VITORIA E DERROTA

    void VerificarHelicoptero()
    {
        if (helicoptero == null || !helicopteroLiberado) return;
        if (Vector2.Distance(jt.position, helicoptero.position) <= raioHelicoptero)
            Terminar(true, "Você embarcou no helicóptero e escapou da Chapada!");
    }

    void Terminar(bool vitoria, string motivo)
    {
        if (estado != Estado.Jogando) return;

        motivoFim = motivo;
        if (vitoria) pontos += 100 + Mathf.RoundToInt(tempoRestante) * 2;
        entrada = Vector2.zero;

        Estado fim = vitoria ? Estado.Vitoria : Estado.Derrota;
        if (usarCutscenes) IniciarCutscene(CenaFim(vitoria), fim, !vitoria && escurecerCenas);
        else estado = fim;
    }

    // ------------------------------------------------------------ PARTICULAS

    void Burst(Vector2 pos, Color cor, int n, float vel)
    {
        for (int i = 0; i < n; i++)
        {
            GameObject go = new GameObject("p");
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * Random.Range(0.05f, 0.14f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Circulo();
            sr.color = cor;
            sr.sortingOrder = 8;

            Particula p = new Particula();
            p.t = go.transform;
            p.sr = sr;
            p.vel = Random.insideUnitCircle.normalized * Random.Range(vel * 0.4f, vel);
            p.vida = p.total = Random.Range(0.3f, 0.7f);
            particulas.Add(p);
        }
    }

    void AtualizarParticulas(float dt)
    {
        for (int i = particulas.Count - 1; i >= 0; i--)
        {
            Particula p = particulas[i];
            p.vida -= dt;
            if (p.vida <= 0f || p.t == null)
            {
                if (p.t != null) Destroy(p.t.gameObject);
                particulas.RemoveAt(i);
                continue;
            }
            p.t.position += (Vector3)(p.vel * dt);
            p.vel *= 1f - Mathf.Min(1f, 4f * dt);
            Color c = p.sr.color;
            c.a = p.vida / p.total;
            p.sr.color = c;
        }
    }

    // ------------------------------------------------------------ AJUDAS

    void Mensagem(string s, float tempo)
    {
        msg = s;
        tMsg = tempo;
    }

    // 0=E 1=SE 2=S 3=SW 4=W 5=NW 6=N 7=NE (ordem das linhas do sprite sheet)
    static int Direcao(Vector2 v)
    {
        float a = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
        int d = Mathf.RoundToInt(-a / 45f);
        return ((d % 8) + 8) % 8;
    }

    Sprite[][] Fatiar(Texture2D tex)
    {
        if (tex == null) return null;

        Sprite[][] r;
        if (cache.TryGetValue(tex, out r)) return r;

        if (suavizarPixels) tex.filterMode = FilterMode.Bilinear;

        int cols = Mathf.Max(1, colunasSheet);
        int rows = Mathf.Max(1, linhasSheet);
        int cw = tex.width / cols;
        int ch = tex.height / rows;

        r = new Sprite[rows][];
        for (int i = 0; i < rows; i++)
        {
            r[i] = new Sprite[cols];
            for (int c = 0; c < cols; c++)
            {
                Rect rect = new Rect(c * cw, tex.height - (i + 1) * ch, cw, ch);
                r[i][c] = Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f), pixelsPorUnidade, 0, SpriteMeshType.FullRect);
            }
        }
        cache[tex] = r;
        return r;
    }

    static Sprite Quadro(Sprite[][] f, int dir, float t, float fps, bool loop)
    {
        if (f == null) return null;
        dir = ((dir % f.Length) + f.Length) % f.Length;
        int n = f[dir].Length;
        int i = (int)(t * fps);
        i = loop ? i % n : Mathf.Min(i, n - 1);
        return f[dir][i];
    }

    static Sprite Circulo()
    {
        if (sprCirculo == null)
        {
            int n = 64;
            Texture2D tex = new Texture2D(n, n);
            tex.filterMode = FilterMode.Bilinear;
            float r = n * 0.5f;
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float dx = x - r + 0.5f;
                    float dy = y - r + 0.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(r - d);   // borda suave
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            sprCirculo = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        }
        return sprCirculo;
    }

    // pacote de municao desenhado por codigo (32x32, filtro suave)
    static Sprite MunicaoGerada()
    {
        if (sprMunicaoGerado == null)
        {
            int n = 32;
            Texture2D tex = new Texture2D(n, n);
            tex.filterMode = FilterMode.Bilinear;
            Color borda = new Color(0.15f, 0.18f, 0.08f);
            Color caixa = new Color(0.38f, 0.45f, 0.2f);
            Color bala = new Color(1f, 0.85f, 0.2f);
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    int gx = x / 2, gy = y / 2;
                    bool dentro = gx >= 1 && gx < 15 && gy >= 3 && gy < 13;
                    bool contorno = dentro && (gx == 1 || gx == 14 || gy == 3 || gy == 12);
                    Color c = Color.clear;
                    if (dentro) c = contorno ? borda : caixa;
                    if (dentro && !contorno && (gx == 4 || gx == 7 || gx == 10) && gy > 5 && gy < 10) c = bala;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            sprMunicaoGerado = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 64f);
        }
        return sprMunicaoGerado;
    }

    // kit medico desenhado por codigo (32x32, filtro suave)
    static Sprite KitGerado()
    {
        if (sprKitGerado == null)
        {
            int n = 32;
            Texture2D tex = new Texture2D(n, n);
            tex.filterMode = FilterMode.Bilinear;
            Color branco = new Color(0.95f, 0.95f, 0.95f);
            Color borda = new Color(0.4f, 0.4f, 0.4f);
            Color cruz = new Color(0.85f, 0.1f, 0.1f);
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    int gx = x / 2, gy = y / 2;
                    bool dentro = gx >= 2 && gx < 14 && gy >= 2 && gy < 14;
                    bool contorno = dentro && (gx == 2 || gx == 13 || gy == 2 || gy == 13);
                    Color c = Color.clear;
                    if (dentro) c = contorno ? borda : branco;
                    bool vert = gx >= 7 && gx <= 8 && gy >= 4 && gy <= 11;
                    bool horiz = gy >= 7 && gy <= 8 && gx >= 4 && gx <= 11;
                    if (dentro && !contorno && (vert || horiz)) c = cruz;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            sprKitGerado = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 64f);
        }
        return sprKitGerado;
    }

    // vinheta (cantos escuros) desenhada por codigo
    static Texture2D Vinheta()
    {
        if (texVinheta == null)
        {
            int n = 128;
            Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            float c = n * 0.5f;
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f - c) / c;
                    float dy = (y + 0.5f - c) / c;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((r - 0.5f) / 0.9f);
                    a = a * a;
                    tex.SetPixel(x, y, new Color(0f, 0f, 0f, a));
                }
            }
            tex.Apply();
            texVinheta = tex;
        }
        return texVinheta;
    }

    // ------------------------------------------------------------ TELAS (OnGUI)

    bool telaVitoria;   // true so enquanto desenha a tela de vitoria (mantem as cores originais)

    GUIStyle Estilo(int tamanho, TextAnchor alinhamento, Color cor, bool negrito)
    {
        if (textoPreto && !telaVitoria)
        {
            bool sombra = cor.r + cor.g + cor.b < 0.1f;   // as sombras viram um halo claro
            cor = sombra ? new Color(1f, 1f, 1f, 1f) : Color.black;
        }
        GUIStyle s = new GUIStyle(GUI.skin.label);
        s.fontSize = tamanho;
        s.alignment = alinhamento;
        s.wordWrap = true;
        s.normal.textColor = cor;
        s.fontStyle = negrito ? FontStyle.Bold : FontStyle.Normal;
        return s;
    }

    // estilo so dos dialogos: a cor vale exatamente a que for passada (nao depende de "Texto Preto")
    GUIStyle EstiloDialogo(int tamanho, TextAnchor alinhamento, Color cor, bool negrito)
    {
        GUIStyle s = new GUIStyle(GUI.skin.label);
        s.fontSize = tamanho;
        s.alignment = alinhamento;
        s.wordWrap = true;
        s.normal.textColor = cor;
        s.fontStyle = negrito ? FontStyle.Bold : FontStyle.Normal;
        return s;
    }

    void Retangulo(Rect r, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    // texto com sombra (no lugar de caixas pretas atras do texto)
    void LabelSombra(Rect r, string t, int fonte, Color cor, TextAnchor a, bool quebra)
    {
        int o = Mathf.Max(1, fonte / 12);
        GUIStyle s = Estilo(fonte, a, new Color(0f, 0f, 0f, 0.85f), true);
        s.wordWrap = quebra;
        GUI.Label(new Rect(r.x + o, r.y + o, r.width, r.height), t, s);
        GUIStyle f = Estilo(fonte, a, cor, true);
        f.wordWrap = quebra;
        GUI.Label(r, t, f);
    }

    void OnGUI()
    {
        if (cam == null || jogador == null) return;

        int w = Screen.width;
        int h = Screen.height;

        if (estado == Estado.Titulo)
        {
            DesenharTitulo(w, h);
            return;
        }

        if (estado == Estado.Selecao)
        {
            DesenharSelecao(w, h);
            return;
        }

        DesenharBarrasMundo();

        if (estado == Estado.Cutscene)
        {
            DesenharCutscene(w, h);
            return;
        }

        DesenharHud(w, h);

        if (estado == Estado.Vitoria || estado == Estado.Derrota)
            DesenharFim(w, h);
    }

    // ---- cutscene: caixa de dialogo com o NOME EM CIMA e texto (PRETO) que aparece letra por letra

    void DesenharCutscene(int w, int h)
    {
        if (cenaAtual == null || idxFala >= cenaAtual.Length) return;

        float fade = Mathf.Clamp01(tCena / 0.6f);
        if (cenaEscura)
            Retangulo(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, Mathf.Clamp01(tCena / 2f) * 0.6f));

        if (barrasCinema)
        {
            float barra = h * 0.09f * fade;
            Retangulo(new Rect(0, 0, w, barra), Color.black);
            Retangulo(new Rect(0, h - barra, w, barra), Color.black);
        }

        Fala f = cenaAtual[idxFala];

        // letra preta precisa de painel claro; se desmarcar, volta ao visual antigo (branco no escuro)
        Color painelCor = dialogoTextoPreto ? new Color(0.93f, 0.88f, 0.75f, 0.97f) : new Color(0.08f, 0.08f, 0.08f, 0.96f);
        Color letra = dialogoTextoPreto ? Color.black : Color.white;

        Rect cx = new Rect(w * 0.1f, h * 0.68f, w * 0.8f, h * 0.2f);
        Painel(cx, fundoCaixaFala, painelCor);

        int g = Mathf.Max(12, h / 30);

        // etiqueta com o nome, ENCIMA da caixa
        GUIStyle nome = EstiloDialogo(Mathf.Max(11, g - 1), TextAnchor.MiddleCenter, letra, true);
        nome.wordWrap = false;
        Vector2 tam = nome.CalcSize(new GUIContent(f.quem));
        float tw = tam.x + g * 2f;
        float th = g * 2f;
        Rect tag = new Rect(cx.x + cx.width * 0.03f, cx.y - th, tw, th);
        Painel(tag, null, painelCor);
        GUI.Label(tag, f.quem, nome);

        int letras = Mathf.Min(f.texto.Length, (int)(tFala * velTexto));
        string visivel = f.texto.Substring(0, letras);
        GUI.Label(new Rect(cx.x + cx.width * 0.03f, cx.y + cx.height * 0.12f, cx.width * 0.94f, cx.height * 0.6f), visivel,
            EstiloDialogo(g, TextAnchor.UpperLeft, letra, false));

        GUIStyle dica = EstiloDialogo(Mathf.Max(9, h / 45), TextAnchor.LowerRight, new Color(letra.r, letra.g, letra.b, 0.6f), false);
        dica.wordWrap = false;
        GUI.Label(new Rect(cx.x, cx.y, cx.width - cx.width * 0.02f, cx.height - 4f),
            "Enter / clique: continuar   |   Esc: pular", dica);
    }

    // ---- elementos visuais do menu

    void FundoMenu(int w, int h, bool selecao)
    {
        Texture2D bg = (selecao && fundoSelecao != null) ? fundoSelecao : fundoTitulo;
        Rect tela = new Rect(0, 0, w, h);

        if (bg != null)
        {
            GUI.DrawTexture(tela, bg, ScaleMode.ScaleAndCrop);
            float esc = selecao ? escurecerFundoSelecao : escurecerFundoTitulo;
            if (esc > 0f) Retangulo(tela, new Color(0f, 0f, 0f, esc));
        }
        else
        {
            int faixas = 24;
            Color topo = new Color(0.32f, 0.04f, 0.04f, 0.97f);
            Color base_ = new Color(0.02f, 0.05f, 0.03f, 0.98f);
            for (int i = 0; i < faixas; i++)
            {
                float t = i / (float)(faixas - 1);
                Retangulo(new Rect(0, h * i / faixas, w, h / (float)faixas + 1f), Color.Lerp(topo, base_, t));
            }
        }

        if (selecao) Envelhecer(tela);
    }

    // aspecto de foto/papel velho na tela de selecao
    void Envelhecer(Rect tela)
    {
        if (efeitoEnvelhecido)
        {
            Retangulo(tela, new Color(0.55f, 0.38f, 0.16f, intensidadeSepia));   // tom sepia
            GUI.color = new Color(1f, 1f, 1f, intensidadeVinheta);
            GUI.DrawTexture(tela, Vinheta(), ScaleMode.StretchToFill, true);
            GUI.color = Color.white;
        }
        if (texturaVelha != null)
        {
            GUI.color = new Color(1f, 1f, 1f, opacidadeTexturaVelha);
            GUI.DrawTexture(tela, texturaVelha, ScaleMode.ScaleAndCrop, true);
            GUI.color = Color.white;
        }
    }

    void PainelMetal(Rect r, Color interno)
    {
        if (textoPreto && !telaVitoria)
        {
            float a = interno.a;
            interno = Color.Lerp(interno, new Color(0.9f, 0.85f, 0.72f), 0.8f);
            interno.a = Mathf.Max(0.92f, a);
        }
        Retangulo(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), new Color(0.06f, 0.06f, 0.06f, 0.95f));
        Retangulo(r, new Color(0.5f, 0.25f, 0.13f));
        Retangulo(new Rect(r.x + 3, r.y + 3, r.width - 6, r.height - 6), interno);
    }

    // painel: usa a imagem se houver, senao o painel desenhado por codigo
    void Painel(Rect r, Texture2D img, Color interno)
    {
        if (img != null) GUI.DrawTexture(r, img, ScaleMode.StretchToFill, true);
        else PainelMetal(r, interno);
    }

    bool Botao(Rect r, string texto, Color cor, int fonte, Texture2D img)
    {
        bool sobre = r.Contains(Event.current.mousePosition);

        if (img != null)
        {
            GUI.color = sobre ? Color.white : new Color(0.88f, 0.88f, 0.88f, 1f);
            GUI.DrawTexture(r, img, ScaleMode.StretchToFill, true);
            GUI.color = Color.white;
            if (textoSobreImagens)
            {
                GUIStyle sti = Estilo(fonte, TextAnchor.MiddleCenter, new Color(0.95f, 0.95f, 0.95f), true);
                sti.wordWrap = false;
                GUI.Label(r, texto, sti);
            }
        }
        else
        {
            Color c = sobre ? Color.Lerp(cor, Color.white, 0.18f) : cor;
            PainelMetal(r, c);
            GUIStyle st = Estilo(fonte, TextAnchor.MiddleCenter, new Color(0.92f, 0.92f, 0.92f), true);
            st.wordWrap = false;
            GUI.Label(r, texto, st);
        }
        return GUI.Button(r, GUIContent.none, GUIStyle.none);
    }

    void TextoComSombra(Rect r, string texto, int fonte, Color cor)
    {
        GUIStyle sombra = Estilo(fonte, TextAnchor.MiddleCenter, new Color(0f, 0f, 0f, 0.9f), true);
        sombra.wordWrap = false;
        GUIStyle frente = Estilo(fonte, TextAnchor.MiddleCenter, cor, true);
        frente.wordWrap = false;
        GUI.Label(new Rect(r.x + 4, r.y + 4, r.width, r.height), texto, sombra);
        GUI.Label(r, texto, frente);
    }

    // ---- tela 1: titulo (PLAY e INFORMACOES)

    static Texture2D texNuclear;

    // desenha por codigo o simbolo de radiacao (trevo nuclear)
    static Texture2D SimboloNuclear()
    {
        if (texNuclear == null)
        {
            int n = 128;
            Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            float c = n * 0.5f;
            float[] centros = { 90f, 210f, 330f };
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f - c) / c;
                    float dy = (y + 0.5f - c) / c;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                    if (ang < 0f) ang += 360f;

                    bool pinta = false;
                    if (r <= 0.17f)
                    {
                        pinta = true;
                    }
                    else if (r >= 0.27f && r <= 0.95f)
                    {
                        foreach (float ct in centros)
                            if (Mathf.Abs(Mathf.DeltaAngle(ang, ct)) <= 30f) pinta = true;
                    }
                    tex.SetPixel(x, y, pinta ? Color.white : Color.clear);
                }
            }
            tex.Apply();
            texNuclear = tex;
        }
        return texNuclear;
    }

    void DesenharTitulo(int w, int h)
    {
        FundoMenu(w, h, false);

        if (imagemTitulo != null)
        {
            // logo em imagem no lugar do titulo desenhado por codigo
            float aspecto = (float)imagemTitulo.width / Mathf.Max(1, imagemTitulo.height);
            float lw = w * larguraTitulo;
            float lh = lw / aspecto;
            float maxH = h * alturaMaxTitulo;
            if (lh > maxH) { lh = maxH; lw = lh * aspecto; }

            Rect rl = new Rect((w - lw) * 0.5f, h * 0.08f + (h * alturaMaxTitulo - lh) * 0.5f, lw, lh);
            GUI.DrawTexture(rl, imagemTitulo, ScaleMode.StretchToFill, true);
        }
        else
        {
            GUIStyle topo = Estilo(Mathf.Max(10, h / 24), TextAnchor.MiddleCenter, new Color(0.85f, 0.8f, 0.7f), true);
            topo.wordWrap = false;
            GUI.Label(new Rect(0, h * 0.05f, w, h * 0.07f), "INVASÃO ZUMBI NA CHAPADA", topo);

            // simbolo nuclear + titulo, lado a lado e centralizados
            Color vermelho = new Color(0.78f, 0.13f, 0.08f);
            int fonte = Mathf.Max(24, h / 6);
            GUIStyle est = Estilo(fonte, TextAnchor.MiddleLeft, vermelho, true);
            est.wordWrap = false;
            GUIStyle sombra = Estilo(fonte, TextAnchor.MiddleLeft, new Color(0f, 0f, 0f, 0.9f), true);
            sombra.wordWrap = false;

            Vector2 tam = est.CalcSize(new GUIContent("DIAMANTINA"));
            float lado = h * 0.2f;
            float gap = h * 0.03f;
            float total = lado + gap + tam.x;
            float x0 = (w - total) * 0.5f;
            float yT = h * 0.11f;
            float altT = h * 0.22f;

            Rect ri = new Rect(x0, yT + (altT - lado) * 0.5f, lado, lado);
            Rect rt = new Rect(x0 + lado + gap, yT, tam.x + 10f, altT);

            GUI.color = new Color(0f, 0f, 0f, 0.9f);
            GUI.DrawTexture(new Rect(ri.x + 4, ri.y + 4, ri.width, ri.height), SimboloNuclear());
            GUI.color = vermelho;
            GUI.DrawTexture(ri, SimboloNuclear());
            GUI.color = Color.white;

            GUI.Label(new Rect(rt.x + 4, rt.y + 4, rt.width, rt.height), "DIAMANTINA", sombra);
            GUI.Label(rt, "DIAMANTINA", est);
        }

        // com o painel de informacoes aberto, os botoes do titulo nao sao desenhados
        // (assim eles nao roubam o clique do botao FECHAR)
        if (mostrarInfo)
        {
            DesenharInformacoes(w, h);
            return;
        }

        LabelSombra(new Rect(0, h * 0.37f, w, h * 0.06f),
            "Modo: Sobrevivência   |   Suprimentos: Críticos   |   Missão: chegar ao helicóptero",
            Mathf.Max(9, h / 38), new Color(0.92f, 0.9f, 0.82f), TextAnchor.MiddleCenter, false);

        Rect play = new Rect(w * 0.35f, h * 0.5f, w * 0.3f, h * 0.15f);
        if (Botao(play, "PLAY", new Color(0.12f, 0.35f, 0.6f), Mathf.Max(18, h / 12), imagemBotaoPlay)) estado = Estado.Selecao;

        Rect info = new Rect(w * 0.375f, h * 0.73f, w * 0.25f, h * 0.09f);
        if (Botao(info, "INFORMAÇÕES", new Color(0.2f, 0.2f, 0.2f), Mathf.Max(10, h / 34), imagemBotaoInformacoes)) mostrarInfo = true;

        LabelSombra(new Rect(0, h * 0.93f, w, h * 0.05f), "Enter = Play   |   I = Informações",
            Mathf.Max(9, h / 45), new Color(1f, 1f, 1f, 0.7f), TextAnchor.MiddleCenter, false);
    }

    void DesenharInformacoes(int w, int h)
    {
        Retangulo(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, 0.55f));

        Rect p = new Rect(w * 0.1f, h * 0.06f, w * 0.8f, h * 0.88f);
        Painel(p, fundoInformacoes, new Color(0.1f, 0.1f, 0.1f, 0.98f));

        int g = Mathf.Max(9, h / 40);
        GUIStyle tit = Estilo(Mathf.Max(14, h / 18), TextAnchor.MiddleCenter, new Color(0.9f, 0.3f, 0.2f), true);
        tit.wordWrap = false;
        GUI.Label(new Rect(p.x, p.y + 6, p.width, h * 0.08f), "INFORMAÇÕES", tit);

        GUIStyle ts = Estilo(g, TextAnchor.UpperCenter, Color.white, true);
        ts.richText = true;

        string esq =
            "<b>HISTÓRIA</b>\n" +
            "Uma infecção tomou a Bahia e os infectados chegaram a Lençóis. Atravesse a zona rural, " +
            "derrote a horda final no abrigo das montanhas e embarque no helicóptero.\n\n" +
            "<b>OBJETIVO</b>\n" +
            "Vá da esquerda para a direita, elimine TODA a horda final e entre no helicóptero.\n\n" +
            "<b>DERROTA</b>\n" +
            "Vida em zero ou tempo esgotado (" + Mathf.RoundToInt(tempoLimite / 60f) + " min).\n\n" +
            "<b>CONTROLES</b>\n" +
            "Mover: W A S D ou setas\n" +
            "Mirar: mouse\n" +
            "Atirar: botão esquerdo, Espaço ou J\n" +
            "Corpo a corpo: botão direito ou K (automático sem munição)";
        GUI.Label(new Rect(p.x + p.width * 0.03f, p.y + h * 0.1f, p.width * 0.44f, p.height - h * 0.22f), esq, ts);

        string dir =
            "<b>INIMIGOS</b>\n" +
            "Andarilho: lento, aparece em grupos (" + tipos[0].vida + " de vida)\n" +
            "Turista Infectado: ágil (" + tipos[1].vida + " de vida)\n" +
            "Trabalhador Rural: resistente (" + tipos[2].vida + " de vida)\n\n" +
            "<b>PONTUAÇÃO</b>\n" +
            "Andarilho: " + tipos[0].pontos + "\n" +
            "Turista Infectado: " + tipos[1].pontos + "\n" +
            "Trabalhador Rural: " + tipos[2].pontos + "\n" +
            "Suprimento coletado: 5\n" +
            "Vitória: +100 e +2 por segundo restante\n\n" +
            "<b>SUPRIMENTOS</b>\n" +
            "Pacote de munição repõe tiros.\n" +
            "Kit médico recupera vida.";
        GUI.Label(new Rect(p.x + p.width * 0.53f, p.y + h * 0.1f, p.width * 0.44f, p.height - h * 0.22f), dir, ts);

        Rect fechar = new Rect(w * 0.4f, p.yMax - h * 0.11f, w * 0.2f, h * 0.075f);
        if (Botao(fechar, "FECHAR", new Color(0.5f, 0.15f, 0.12f), Mathf.Max(10, h / 32), imagemBotaoFechar)) mostrarInfo = false;
    }

    // ---- tela 2: escolha do personagem

    void DesenharSelecao(int w, int h)
    {
        FundoMenu(w, h, true);

        TextoComSombra(new Rect(0, h * 0.05f, w, h * 0.14f), "ESCOLHA SEU PERSONAGEM",
            Mathf.Max(18, h / 12), new Color(0.85f, 0.2f, 0.12f));

        // cartoes dos personagens (lado esquerdo)
        float cw = w * 0.2f;
        float ch = h * 0.52f;
        float espaco = w * 0.03f;
        float x0 = w * 0.07f;
        float y0 = h * 0.22f;
        int g = Mathf.Max(11, h / 30);

        DesenharCartaoHeroi(new Rect(x0, y0, cw, ch), 0, "Capitã Silva", "[1]", capita, retratoCapita, g);
        DesenharCartaoHeroi(new Rect(x0 + cw + espaco, y0, cw, ch), 1, "Capitão Silva", "[2]", capitao, retratoCapitao, g);

        // painel de missao (lado direito)
        Rect pm = new Rect(w * 0.55f, y0, w * 0.38f, ch);
        Painel(pm, fundoPainelMissao, new Color(0.1f, 0.1f, 0.1f, 0.95f));

        GUIStyle tm = Estilo(Mathf.Max(13, h / 24), TextAnchor.MiddleCenter, new Color(0.9f, 0.3f, 0.2f), true);
        tm.wordWrap = false;
        GUI.Label(new Rect(pm.x, pm.y + 6, pm.width, h * 0.07f), "MISSÃO", tm);

        GUIStyle ts = Estilo(Mathf.Max(9, h / 40), TextAnchor.UpperLeft, Color.white, true);
        ts.richText = true;
        string texto =
            "<b>OBJETIVO</b>\n" +
            "Cruze a zona rural da esquerda para a direita, elimine TODA a horda final e entre no helicóptero.\n\n" +
            "<b>DERROTA</b>\n" +
            "Vida em zero ou tempo esgotado (" + Mathf.RoundToInt(tempoLimite / 60f) + " min).\n\n" +
            "<b>CONTROLES</b>\n" +
            "Mover: W A S D ou setas\n" +
            "Mirar: mouse\n" +
            "Atirar: clique, Espaço ou J\n" +
            "Sem balas: corpo a corpo (K)";
        GUI.Label(new Rect(pm.x + pm.width * 0.06f, pm.y + h * 0.08f, pm.width * 0.88f, pm.height - h * 0.1f), texto, ts);

        Rect voltar = new Rect(w * 0.27f, h * 0.84f, w * 0.18f, h * 0.085f);
        if (Botao(voltar, "VOLTAR", new Color(0.25f, 0.25f, 0.25f), Mathf.Max(10, h / 32), imagemBotaoVoltar)) estado = Estado.Titulo;

        Rect comecar = new Rect(w * 0.5f, h * 0.84f, w * 0.23f, h * 0.085f);
        if (Botao(comecar, "COMEÇAR", new Color(0.15f, 0.5f, 0.2f), Mathf.Max(10, h / 28), imagemBotaoComecar)) Comecar();
    }

    void DesenharCartaoHeroi(Rect r, int indice, string nome, string tecla, SheetsHeroi sh, Texture2D retrato, int g)
    {
        bool sel = heroiEscolhido == indice;
        bool sobre = r.Contains(Event.current.mousePosition);

        // fundo do cartao: imagem (se houver) ou painel por codigo
        Texture2D img = null;
        if (sel && fundoCartaoSelecionado != null) img = fundoCartaoSelecionado;
        else if (fundoCartao != null) img = fundoCartao;

        if (img != null)
        {
            if (sel && fundoCartaoSelecionado == null) GUI.color = new Color(0.75f, 1f, 0.75f, 1f);   // so tinge de verde
            else if (!sel && !sobre) GUI.color = new Color(0.9f, 0.9f, 0.9f, 1f);
            GUI.DrawTexture(r, img, ScaleMode.StretchToFill, true);
            GUI.color = Color.white;
        }
        else
        {
            Color interno = sel ? new Color(0.14f, 0.38f, 0.16f, 0.95f)
                                : (sobre ? new Color(0.22f, 0.22f, 0.22f, 0.95f) : new Color(0.12f, 0.12f, 0.12f, 0.95f));
            PainelMetal(r, interno);
        }

        if (retrato != null)
        {
            float lado = Mathf.Min(r.width * 0.95f, r.height * 0.72f);
            Rect foto = new Rect(r.x + (r.width - lado) * 0.5f, r.y + 8f, lado, lado);
            GUI.DrawTexture(foto, retrato, ScaleMode.ScaleToFit, true);
        }
        else if (sh != null && sh.parado != null)
        {
            Texture2D t = sh.parado;
            int cols = Mathf.Max(1, colunasSheet);
            int rows = Mathf.Max(1, linhasSheet);
            float cwp = (float)t.width / cols;
            float chp = (float)t.height / rows;
            int linha = 2;
            Rect uv = new Rect(0f, 1f - (linha + 1) * chp / t.height, cwp / t.width, chp / t.height);
            float lado = Mathf.Min(r.width * 0.95f, r.height * 0.72f);
            Rect foto = new Rect(r.x + (r.width - lado) * 0.5f, r.y + 8f, lado, lado);
            GUI.DrawTextureWithTexCoords(foto, t, uv);
        }

        LabelSombra(new Rect(r.x, r.y + r.height * 0.76f, r.width, r.height * 0.13f), nome, g,
            Color.white, TextAnchor.MiddleCenter, false);
        LabelSombra(new Rect(r.x, r.y + r.height * 0.88f, r.width, r.height * 0.1f),
            sel ? "SELECIONADO" : tecla, Mathf.Max(11, g - 3),
            sel ? new Color(0.6f, 1f, 0.6f) : new Color(1f, 1f, 1f, 0.75f), TextAnchor.MiddleCenter, false);

        if (GUI.Button(r, GUIContent.none, GUIStyle.none)) EscolherHeroi(indice);
    }

    // barras de vida em cima do jogador e dos zumbis feridos
    void BarraMundo(Vector3 mundo, float frac, float larguraUnidades, Color cor)
    {
        Vector3 sp = cam.WorldToScreenPoint(mundo);
        if (sp.z < 0f) return;

        float ppu = Screen.height / (2f * cam.orthographicSize);
        float bw = larguraUnidades * ppu;
        float bh = Mathf.Max(4f, 0.09f * ppu);
        float x = sp.x - bw * 0.5f;
        float y = Screen.height - sp.y - bh;

        Retangulo(new Rect(x - 1f, y - 1f, bw + 2f, bh + 2f), new Color(0f, 0f, 0f, 0.8f));
        Retangulo(new Rect(x, y, bw * Mathf.Clamp01(frac), bh), cor);
    }

    void DesenharBarrasMundo()
    {
        if (estado != Estado.Jogando || cam == null) return;

        if (barraVidaSobreJogador)
        {
            float fj = vidaMaxima > 0 ? Mathf.Clamp01((float)vida / vidaMaxima) : 0f;
            BarraMundo(jt.position + new Vector3(0f, 0.6f, 0f), fj, 0.8f,
                Color.Lerp(new Color(0.85f, 0.1f, 0.1f), new Color(0.2f, 0.85f, 0.2f), fj));
        }

        foreach (Zumbi z in zumbis)
        {
            if (z.morto || z.t == null) continue;
            int max = tipos[z.tipo].vida;
            if (z.vida >= max) continue;   // so aparece depois de levar dano
            float esc = tipos[z.tipo].escala;
            BarraMundo(z.t.position + new Vector3(0f, 0.6f * esc, 0f), (float)z.vida / max, 0.7f * esc,
                new Color(0.85f, 0.1f, 0.1f));
        }
    }

    // fundo de um painel do HUD: imagem (se houver) ou painel escuro
    void FundoPainelHud(Rect r)
    {
        if (fundoHud != null) GUI.DrawTexture(r, fundoHud, ScaleMode.StretchToFill, true);
        else PainelMetal(r, new Color(0.08f, 0.08f, 0.08f, 0.88f));
    }

    // uma linha do HUD: rotulo a esquerda, valor a direita
    void LinhaHud(Rect r, string rotulo, string valor, Color corValor, int fonte)
    {
        GUIStyle a = Estilo(fonte, TextAnchor.MiddleLeft, new Color(1f, 1f, 1f, 0.7f), true);
        a.wordWrap = false;
        GUIStyle b = Estilo(fonte, TextAnchor.MiddleRight, corValor, true);
        b.wordWrap = false;
        GUI.Label(r, rotulo, a);
        GUI.Label(r, valor, b);
    }

    void DesenharHud(int w, int h)
    {
        float m = Mathf.Max(8f, h * 0.015f);

        // linha da missao (desenhada antes dos paineis, que ficam por cima)
        DesenharLinhaMissao(w, h);
        DesenharGravacao(w, h);

        // ---- painel no canto superior esquerdo: vida em cima, depois uma linha para cada informacao
        float pw = w * larguraHud;
        float ph = h * alturaHud;
        Rect pr = new Rect(m, m, pw, ph);
        FundoPainelHud(pr);

        float pad = pw * margemInternaHud;
        float ix = pr.x + pad;
        float iw = pr.width - pad * 2f;
        float iy = pr.y + pad * 0.8f;
        float ih = pr.height - pad * 1.6f;

        float bh = ih * 0.28f;       // altura da barra de vida
        float gap = ih * 0.06f;
        float rh = (ih - bh - gap) / 3f;   // altura de cada linha
        int fb = Mathf.Max(9, (int)(bh * 0.6f));
        int fr = Mathf.Max(9, (int)(rh * 0.62f));

        // barra de vida
        float frac = vidaMaxima > 0 ? Mathf.Clamp01((float)vida / vidaMaxima) : 0f;
        Retangulo(new Rect(ix - 1f, iy - 1f, iw + 2f, bh + 2f), new Color(0f, 0f, 0f, 0.8f));
        Retangulo(new Rect(ix, iy, iw * frac, bh), Color.Lerp(new Color(0.85f, 0.1f, 0.1f), new Color(0.2f, 0.85f, 0.2f), frac));
        GUIStyle sv = Estilo(fb, TextAnchor.MiddleCenter, Color.white, true);
        sv.wordWrap = false;
        GUI.Label(new Rect(ix, iy, iw, bh), "VIDA  " + vida + " / " + vidaMaxima, sv);

        // linhas: municao, pontos, horda
        float y = iy + bh + gap;
        string vm = municao > 0 ? municao + " / " + municaoMaxima : "CORPO A CORPO";
        Color cm = municao <= 0 ? new Color(1f, 0.4f, 0.35f) : (municao <= 8 ? new Color(1f, 0.75f, 0.3f) : Color.white);
        LinhaHud(new Rect(ix, y, iw, rh), "MUNIÇÃO", vm, cm, fr);
        Retangulo(new Rect(ix, y + rh, iw, 1f), new Color(1f, 1f, 1f, 0.12f));

        y += rh;
        LinhaHud(new Rect(ix, y, iw, rh), "PONTOS", pontos.ToString(), new Color(1f, 0.95f, 0.6f), fr);
        Retangulo(new Rect(ix, y + rh, iw, 1f), new Color(1f, 1f, 1f, 0.12f));

        y += rh;
        LinhaHud(new Rect(ix, y, iw, rh), "HORDA", hordaRestante + " / " + hordaTotal, Color.white, fr);

        // ---- quadro da MISSAO (clique ou tecla Q liga/desliga a linha do caminho)
        if (estado == Estado.Jogando)
        {
            Rect qr = new Rect(m, pr.yMax + m * 0.8f, pw, Mathf.Max(h * 0.14f, 52f));
            rectMissao = qr;
            FundoPainelHud(qr);
            if (qr.Contains(Event.current.mousePosition)) Retangulo(qr, new Color(1f, 1f, 1f, 0.15f));

            float qx = qr.x + pad;
            float qw = qr.width - pad * 2f;
            float qh = qr.height - pad * 1.2f;
            float ql = qh / 3f;
            float qyy = qr.y + pad * 0.6f;
            int fq = Mathf.Max(9, (int)(ql * 0.62f));

            GUIStyle qt = Estilo(fq, TextAnchor.MiddleLeft, Color.white, true);
            qt.wordWrap = false;
            GUI.Label(new Rect(qx, qyy, qw, ql), "MISSÃO", qt);
            string objQ = helicopteroLiberado ? "Embarque no helicóptero"
                                              : "Elimine a horda: " + (hordaTotal - hordaRestante) + "/" + hordaTotal;
            GUI.Label(new Rect(qx, qyy + ql, qw, ql), objQ, qt);
            GUI.Label(new Rect(qx, qyy + ql * 2f, qw, ql), linhaMissao ? "Caminho: LIGADO (Q)" : "Mostrar caminho (Q)", qt);

            if (GUI.Button(qr, GUIContent.none, GUIStyle.none)) linhaMissao = !linhaMissao;
        }
        else
        {
            rectMissao = new Rect(0f, 0f, 0f, 0f);
        }

        // ---- painel do tempo, canto superior direito
        float tw = w * 0.14f;
        float th = h * 0.11f;
        Rect tr = new Rect(w - tw - m, m, tw, th);
        FundoPainelHud(tr);
        int seg = Mathf.CeilToInt(tempoRestante);
        string tempo = (seg / 60).ToString("00") + ":" + (seg % 60).ToString("00");
        Color cT = tempoRestante < 30f ? new Color(1f, 0.3f, 0.3f) : Color.white;
        GUIStyle rot = Estilo(Mathf.Max(8, (int)(th * 0.2f)), TextAnchor.UpperCenter, new Color(1f, 1f, 1f, 0.65f), true);
        rot.wordWrap = false;
        GUI.Label(new Rect(tr.x, tr.y + th * 0.08f, tr.width, th * 0.3f), "TEMPO", rot);
        GUIStyle stt = Estilo(Mathf.Max(14, (int)(th * 0.42f)), TextAnchor.MiddleCenter, cT, true);
        stt.wordWrap = false;
        GUI.Label(new Rect(tr.x, tr.y + th * 0.3f, tr.width, th * 0.62f), tempo, stt);

        int gm = Mathf.Max(14, h / 32);

        // mensagem central (sem caixa preta: so texto com sombra)
        if (tMsg > 0f && estado == Estado.Jogando)
        {
            LabelSombra(new Rect(w * 0.3f, m, w * 0.4f, h * 0.12f), msg, gm,
                Color.white, TextAnchor.UpperCenter, true);
        }

        // objetivo (texto)
        if (estado == Estado.Jogando)
        {
            string obj = helicopteroLiberado ? "Objetivo: entre no HELICÓPTERO" : "Objetivo: chegue ao abrigo e elimine a horda";
            LabelSombra(new Rect(0, h - h * 0.07f, w, h * 0.06f), obj, gm,
                new Color(1f, 0.95f, 0.5f), TextAnchor.MiddleCenter, false);
        }
    }

    // ---------------------------------------------------------- PERCURSO DA MISSAO

    // Percurso desenhado sobre o print do mapa (pixels da imagem; y cresce para baixo).
    // O 1o ponto e o INICIO do jogo e o ultimo e o X do HELICOPTERO; os do meio sao as curvas.
    static readonly Vector2[] desenhoPx = new Vector2[]
    {
        new Vector2(100, 194f), new Vector2(83, 200f), new Vector2(68, 216f), new Vector2(91, 236f),
        new Vector2(134, 259f), new Vector2(162, 282f), new Vector2(214, 310f), new Vector2(266, 323f),
        new Vector2(294, 338f), new Vector2(355, 356f), new Vector2(375, 354f), new Vector2(428, 332f),
        new Vector2(449, 312f), new Vector2(483, 291f), new Vector2(532, 276f), new Vector2(568, 257f),
        new Vector2(588, 256f), new Vector2(604, 237f), new Vector2(609, 226f), new Vector2(604, 219f),
        new Vector2(558, 206f), new Vector2(517, 169f), new Vector2(496, 157f), new Vector2(442, 145f),
        new Vector2(422, 136f), new Vector2(389, 104f), new Vector2(369, 94f), new Vector2(342, 95f),
        new Vector2(333, 91f)
    };

    // converte o desenho para coordenadas do mundo, ancorando o inicio no jogador e o X no helicoptero
    List<Vector2> PercursoDesenhado()
    {
        List<Vector2> r = new List<Vector2>();
        if (helicoptero == null || desenhoPx.Length < 3) return r;

        Vector2 a = desenhoPx[0];
        Vector2 b = desenhoPx[desenhoPx.Length - 1];
        Vector2 ini = posInicial;
        Vector2 fim = helicoptero.position;

        float dx = b.x - a.x;
        float dy = a.y - b.y;   // a imagem tem o y para baixo
        float sx = Mathf.Abs(dx) > 1f ? (fim.x - ini.x) / dx : 0f;
        float sy = Mathf.Abs(dy) > 1f ? (fim.y - ini.y) / dy : 0f;
        float comp = new Vector2(dx, dy).magnitude;
        float su = comp > 1f ? Vector2.Distance(ini, fim) / comp : 1f;
        // o mapa 2D tem a mesma escala nos dois eixos: se os dois lados discordam muito, usa a escala pelo comprimento
        if (sx <= 0f || sy <= 0f || sx / sy > 1.6f || sy / sx > 1.6f) { sx = su; sy = su; }

        for (int i = 1; i < desenhoPx.Length - 1; i++)
        {
            Vector2 q = desenhoPx[i];
            r.Add(ini + new Vector2((q.x - a.x) * sx, (a.y - q.y) * sy));
        }
        Debug.Log("[Rota] Percurso desenhado aplicado: " + r.Count + " curvas entre o inicio " + ini + " e o helicoptero " + fim + " (escala " + sx.ToString("F3") + " x " + sy.ToString("F3") + " unidades por pixel).");
        return r;
    }

    // curvas do percurso, em ordem: percurso desenhado > gravadas no jogo > Pontos Da Rota > filhos do objeto "Rota" > Pontos Manuais
    List<Vector2> PontosDoPercurso()
    {
        List<Vector2> r = new List<Vector2>();
        if (usarPercursoDesenhado)
        {
            r = PercursoDesenhado();
            if (r.Count > 0) return r;
        }
        if (pontosGravados.Count > 0) { r.AddRange(pontosGravados); return r; }

        if (pontosDaRota != null)
            foreach (Transform t in pontosDaRota)
                if (t != null) r.Add(t.position);
        if (r.Count > 0) return r;

        if (!string.IsNullOrEmpty(nomeObjetoRota))
        {
            GameObject g = GameObject.Find(nomeObjetoRota);
            if (g != null)
                foreach (Transform c in g.transform) r.Add(c.position);
        }
        if (r.Count > 0) return r;

        if (pontosManuais != null) r.AddRange(pontosManuais);
        return r;
    }

    void ControlarGravacaoRota()
    {
        if (Input.GetKeyDown(KeyCode.F5))
        {
            if (!gravandoRota)
            {
                gravandoRota = true;
                usarPercursoDesenhado = false;   // gravando o seu proprio percurso
                pontosGravados.Clear();
                naBordaRota = false;
                Mensagem("GRAVANDO ROTA: ande pelo caminho e aperte F5 em cada curva. F9 aplica.", 4f);
            }
            pontosGravados.Add(jt.position);
            Mensagem("Ponto " + pontosGravados.Count + " marcado", 1.2f);
        }

        if (Input.GetKeyDown(KeyCode.F6) && pontosGravados.Count > 0)
        {
            pontosGravados.RemoveAt(pontosGravados.Count - 1);
            Mensagem("Ultimo ponto apagado (" + pontosGravados.Count + " restantes)", 1.5f);
        }

        if (Input.GetKeyDown(KeyCode.F7))
        {
            pontosGravados.Clear();
            gravandoRota = false;
            usarPercursoDesenhado = true;
            PlayerPrefs.DeleteKey(chaveRota);
            limitarTrajetoria = true;
            tRotaPendente = 0.05f;
            Mensagem("Percurso gravado apagado. Voltou ao percurso desenhado.", 3f);
        }

        if (Input.GetKeyDown(KeyCode.F9) && pontosGravados.Count > 0)
        {
            gravandoRota = false;
            SalvarRota();
            limitarTrajetoria = true;
            tRotaPendente = 0.05f;
            Mensagem("Rota aplicada: " + pontosGravados.Count + " pontos (salva)", 3f);
        }
    }

    void SalvarRota()
    {
        System.Globalization.CultureInfo ci = System.Globalization.CultureInfo.InvariantCulture;
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        for (int i = 0; i < pontosGravados.Count; i++)
        {
            if (i > 0) sb.Append(';');
            sb.Append(pontosGravados[i].x.ToString("F2", ci)).Append(',').Append(pontosGravados[i].y.ToString("F2", ci));
        }
        PlayerPrefs.SetString(chaveRota, sb.ToString());
        PlayerPrefs.Save();
        Debug.Log("[Rota] Percurso salvo (" + pontosGravados.Count + " pontos): " + sb.ToString().Replace(";", "  |  ")
                  + "   -> tambem pode colar em 'Pontos Manuais' no Inspector.");
    }

    void CarregarRotaSalva()
    {
        pontosGravados.Clear();
        string txt = PlayerPrefs.GetString(chaveRota, "");
        if (string.IsNullOrEmpty(txt)) return;

        System.Globalization.CultureInfo ci = System.Globalization.CultureInfo.InvariantCulture;
        foreach (string par in txt.Split(';'))
        {
            string[] xy = par.Split(',');
            float x, y;
            if (xy.Length == 2
                && float.TryParse(xy[0], System.Globalization.NumberStyles.Float, ci, out x)
                && float.TryParse(xy[1], System.Globalization.NumberStyles.Float, ci, out y))
                pontosGravados.Add(new Vector2(x, y));
        }
        if (pontosGravados.Count > 0) Debug.Log("[Rota] Percurso salvo carregado: " + pontosGravados.Count + " pontos. (F7 no jogo apaga)");
    }

    // pontos numerados na tela enquanto voce grava
    void DesenharGravacao(int w, int h)
    {
        if (!gravandoRota || estado != Estado.Jogando || cam == null) return;

        Texture bola = Circulo().texture;
        float dpx = Mathf.Max(8f, 0.3f * h / (2f * cam.orthographicSize));
        for (int i = 0; i < pontosGravados.Count; i++)
        {
            Vector3 sp = cam.WorldToScreenPoint(pontosGravados[i]);
            float x = sp.x;
            float y = h - sp.y;
            if (x < -50f || x > w + 50f || y < -50f || y > h + 50f) continue;

            GUI.color = new Color(0f, 0f, 0f, 0.9f);
            GUI.DrawTexture(new Rect(x - dpx * 0.65f, y - dpx * 0.65f, dpx * 1.3f, dpx * 1.3f), bola);
            GUI.color = new Color(0.2f, 0.9f, 1f);
            GUI.DrawTexture(new Rect(x - dpx * 0.5f, y - dpx * 0.5f, dpx, dpx), bola);
            GUI.color = Color.white;
            TextoAmarelo(new Rect(x - 20f, y - dpx - 22f, 40f, 20f), (i + 1).ToString(), Mathf.Max(10, h / 42), TextAnchor.MiddleCenter);
        }

        TextoAmarelo(new Rect(0f, h * 0.8f, w, h * 0.05f),
            "GRAVANDO ROTA: " + pontosGravados.Count + " ponto(s)   |   F5 marca   F6 desfaz   F7 apaga   F9 aplica",
            Mathf.Max(11, h / 38), TextAnchor.MiddleCenter);
    }

    // a seta aponta para um ponto ~4 unidades a frente NO CAMINHO (e nao em linha reta atraves de casas)
    Vector2 AlvoSeta()
    {
        if (!rotaPronta) return AlvoObjetivo();

        MontarLinhaMissao(ptsSeta);
        float falta = 4f;
        for (int i = 0; i < ptsSeta.Count - 1; i++)
        {
            Vector2 a = ptsSeta[i];
            Vector2 b = ptsSeta[i + 1];
            float seg = Vector2.Distance(a, b);
            if (seg < 0.0001f) continue;
            if (seg >= falta) return Vector2.Lerp(a, b, falta / seg);
            falta -= seg;
        }
        return ptsSeta.Count > 0 ? ptsSeta[ptsSeta.Count - 1] : AlvoObjetivo();
    }

    // pontos do caminho que FALTA: do jogador ate o destino (segue a rota que desvia dos obstaculos)
    void MontarLinhaMissao(List<Vector2> pts)
    {
        pts.Clear();
        Vector2 pj = jt.position;
        pts.Add(pj);

        if (rotaPronta && rota.Count >= 2)
        {
            int melhorI = 0;
            float melhor = float.MaxValue;
            Vector2 melhorQ = pj;
            for (int i = 0; i < rota.Count - 1; i++)
            {
                Vector2 a = rota[i];
                Vector2 ab = rota[i + 1] - a;
                float l2 = ab.sqrMagnitude;
                float t = l2 > 0.0001f ? Mathf.Clamp01(Vector2.Dot(pj - a, ab) / l2) : 0f;
                Vector2 q = a + ab * t;
                float d = (pj - q).sqrMagnitude;
                if (d < melhor) { melhor = d; melhorI = i; melhorQ = q; }
            }
            pts.Add(melhorQ);
            for (int i = melhorI + 1; i < rota.Count; i++) pts.Add(rota[i]);
        }
        else
        {
            pts.Add(AlvoObjetivo());   // sem rota calculada: linha reta ate o objetivo
        }
    }

    // texto amarelo com contorno escuro (nao depende da opcao "Texto Preto")
    void TextoAmarelo(Rect r, string t, int fonte, TextAnchor a)
    {
        GUIStyle c = EstiloDialogo(fonte, a, new Color(0f, 0f, 0f, 0.9f), true);
        c.wordWrap = false;
        int o = Mathf.Max(1, fonte / 10);
        GUI.Label(new Rect(r.x + o, r.y, r.width, r.height), t, c);
        GUI.Label(new Rect(r.x - o, r.y, r.width, r.height), t, c);
        GUI.Label(new Rect(r.x, r.y + o, r.width, r.height), t, c);
        GUI.Label(new Rect(r.x, r.y - o, r.width, r.height), t, c);
        GUIStyle f = EstiloDialogo(fonte, a, new Color(1f, 0.88f, 0.05f), true);
        f.wordWrap = false;
        GUI.Label(r, t, f);
    }

    // linha de pontinhos amarelos "andando" ate o destino + marcador com a distancia
    void DesenharLinhaMissao(int w, int h)
    {
        if (!linhaMissao || estado != Estado.Jogando || cam == null || jt == null) return;

        MontarLinhaMissao(ptsLinha);
        if (ptsLinha.Count < 2) return;

        Color amarelo = new Color(1f, 0.88f, 0.05f);
        Color contorno = new Color(0f, 0f, 0f, 0.85f);
        float ppu = h / (2f * cam.orthographicSize);
        float passo = Mathf.Max(0.3f, espacamentoLinhaMissao);
        float dpx = Mathf.Max(5f, 0.16f * ppu);
        Texture bola = Circulo().texture;

        float total = 0f;
        float proximo = (Time.time * 1.6f) % passo;   // os pontos correm em direcao ao destino
        int guarda = 0;
        for (int i = 0; i < ptsLinha.Count - 1 && guarda < 2000; i++)
        {
            Vector2 a = ptsLinha[i];
            Vector2 b = ptsLinha[i + 1];
            float seg = Vector2.Distance(a, b);
            if (seg < 0.0001f) continue;

            while (proximo <= total + seg && guarda < 2000)
            {
                guarda++;
                Vector2 p = Vector2.Lerp(a, b, (proximo - total) / seg);
                Vector3 sp = cam.WorldToScreenPoint(p);
                float x = sp.x;
                float y = h - sp.y;
                if (x > -dpx && x < w + dpx && y > -dpx && y < h + dpx)
                {
                    float k = dpx * 0.65f;
                    GUI.color = contorno;
                    GUI.DrawTexture(new Rect(x - k, y - k, k * 2f, k * 2f), bola);
                    GUI.color = amarelo;
                    GUI.DrawTexture(new Rect(x - dpx * 0.5f, y - dpx * 0.5f, dpx, dpx), bola);
                }
                proximo += passo;
            }
            total += seg;
        }
        GUI.color = Color.white;

        // marcador do destino
        Vector2 fim = ptsLinha[ptsLinha.Count - 1];
        Vector3 sf = cam.WorldToScreenPoint(fim);
        float fx = sf.x;
        float fy = h - sf.y;
        if (fx > 0f && fx < w && fy > 0f && fy < h)
        {
            float R = dpx * 2.4f;
            GUI.color = new Color(0f, 0f, 0f, 0.9f);
            GUI.DrawTexture(new Rect(fx - R * 0.62f, fy - R * 0.62f, R * 1.24f, R * 1.24f), bola);
            GUI.color = amarelo;
            GUI.DrawTexture(new Rect(fx - R * 0.5f, fy - R * 0.5f, R, R), bola);
            GUI.color = new Color(0f, 0f, 0f, 0.9f);
            GUI.DrawTexture(new Rect(fx - R * 0.18f, fy - R * 0.18f, R * 0.36f, R * 0.36f), bola);
            GUI.color = Color.white;

            string nome = helicopteroLiberado ? "Helicóptero" : "Destino: helicóptero";
            TextoAmarelo(new Rect(fx - 150f, fy - R - 26f, 300f, 24f),
                nome + " - " + Mathf.RoundToInt(total) + " m", Mathf.Max(11, h / 36), TextAnchor.MiddleCenter);
        }
    }

    Vector2 AlvoObjetivo()
    {
        if (helicopteroLiberado && helicoptero != null) return helicoptero.position;

        // centro da horda restante
        Vector2 soma = Vector2.zero;
        int n = 0;
        foreach (Zumbi z in zumbis)
        {
            if (!z.horda || z.morto || z.t == null) continue;
            soma += (Vector2)z.t.position;
            n++;
        }
        if (n > 0) return soma / n;
        if (helicoptero != null) return helicoptero.position;
        return (Vector2)jt.position + Vector2.right;
    }

    void DesenharFim(int w, int h)
    {
        bool venceu = estado == Estado.Vitoria;
        telaVitoria = venceu;

        if (fundoFim != null) GUI.DrawTexture(new Rect(0, 0, w, h), fundoFim, ScaleMode.ScaleAndCrop);
        Retangulo(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, opacidadeFundoFim));

        LabelSombra(new Rect(0, h * 0.15f, w, h * 0.18f), venceu ? "VITÓRIA!" : "DERROTA",
            Mathf.Max(30, h / 8), venceu ? new Color(0.4f, 1f, 0.4f) : new Color(1f, 0.3f, 0.3f),
            TextAnchor.MiddleCenter, false);

        int g = Mathf.Max(16, h / 26);
        LabelSombra(new Rect(w * 0.1f, h * 0.35f, w * 0.8f, h * 0.1f), motivoFim, g,
            Color.white, TextAnchor.MiddleCenter, true);

        int usado = Mathf.RoundToInt(tempoLimite - tempoRestante);
        string stats =
            "PONTUAÇÃO FINAL: " + pontos + "\n" +
            "Zumbis eliminados: " + abates + "\n" +
            "Horda final restante: " + hordaRestante + "/" + hordaTotal + "\n" +
            "Tempo: " + (usado / 60).ToString("00") + ":" + (usado % 60).ToString("00");
        LabelSombra(new Rect(w * 0.1f, h * 0.47f, w * 0.8f, h * 0.28f), stats, Mathf.Max(18, h / 22),
            new Color(1f, 0.95f, 0.6f), TextAnchor.UpperCenter, true);

        GUIStyle bs = new GUIStyle(GUI.skin.button);
        bs.fontSize = Mathf.Max(16, h / 28);
        bool novo = GUI.Button(new Rect(w * 0.35f, h * 0.78f, w * 0.3f, h * 0.09f), "JOGAR DE NOVO (R)", bs);
        telaVitoria = false;
        if (novo) Reiniciar();
    }
}