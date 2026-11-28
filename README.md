# Invasão Zumbi na Chapada — Diamantina

Jogo 2D top-down feito na Unity 6 com sprites animados, física 2D e sistema de partículas. Uma infecção chegou à zona rural da Chapada Diamantina. A Capitã ou o Capitão Silva precisa atravessar os campos, enfrentar os zumbis, derrotar a horda final e entrar no helicóptero de evacuação, no abrigo das montanhas.

**Jogar:** https://play.unity.com/en/games/6f43f248-4784-42b5-b723-c9b164c9ee8c/invasao-zumbi-diamantina-prova
**Vídeo de demonstração:** https://play.unity.com/en/games/6f43f248-4784-42b5-b723-c9b164c9ee8c/invasao-zumbi-diamantina-prova

## Objetivo

- Atravessar a zona rural, em geral da esquerda para a direita.
- Chegar ao ponto de evacuação e eliminar **toda** a horda final.
- Entrar no helicóptero. Só chegar ou só matar não encerra a partida.
- Sobreviver: a partida termina em derrota se a vida chegar a zero ou se o tempo (7 minutos) acabar.

## Como jogar


1. Na tela inicial, clique em **PLAY** e escolha entre **Capitã Silva** e **Capitão Silva**.
3. Clique em **COMEÇAR**, acompanhe a cena de abertura e jogue.
4. Para ver as regras, use o botão **INFORMAÇÕES** na tela inicial.
5. Ao terminar, a tela final mostra vitória ou derrota e a pontuação. Use **R** ou o botão para jogar de novo.

### Controles

| Ação | Tecla |
|---|---|
| Mover (4 direções) | W A S D ou setas |
| Mirar | Mouse |
| Atirar | Botão esquerdo, Espaço ou J |
| Corpo a corpo | Botão direito ou K (automático quando a munição acaba) |
| Liga/desliga a linha do caminho | Q |
| Menu: Play / Informações | Enter / I |
| Menu: escolher personagem | 1 e 2 ou setas |
| Voltar ou pular cena | Esc |

## Elementos do jogo

| Elemento | Descrição |
|---|---|
| Capitã Silva e Capitão Silva | Sobreviventes jogáveis, com animações de parado, corrida, tiro, corpo a corpo e morte |
| Andarilho | Zumbi lento que aparece em grupos (2 de vida) |
| Turista Infectado | Zumbi ágil (2 de vida) |
| Trabalhador Rural Infectado | Zumbi resistente (6 de vida) |
| Horda final | 42 zumbis que despertam quando o jogador chega perto |
| Munição e kit médico | Caem dos zumbis; se a munição acabar, cai um pacote perto do jogador |
| Helicóptero | Ponto de evacuação, liberado só depois de eliminar a horda |
| Barras de vida | Sobre o jogador e sobre os zumbis feridos, além do HUD |
| Cutscenes | Abertura, aviso da horda, munição acabando, vitória e derrota |
| Linha do caminho | Linha azul que guia o jogador até o destino |

## Pontuação

| Ação | Pontos |
|---|---|
| Andarilho eliminado | 10 |
| Turista Infectado eliminado | 20 |
| Trabalhador Rural eliminado | 40 |
| Suprimento coletado | 5 |
| Vitória | +100 e +2 por segundo restante |

## Regras resumidas

- Vida inicial de 100 pontos. O contato dos zumbis machuca o jogador.
- Munição inicial de 30 tiros (máximo de 60). Sem munição, o personagem luta corpo a corpo e nunca fica indefeso.
- Derrota: vida em zero ou tempo esgotado.
- Vitória: horda final eliminada e jogador dentro do helicóptero.

## Como foi feito

- **Engine:** Unity 6 (6000.3.0f1), projeto 2D com URP, a partir do pacote ZombieRural.
- **Linguagem:** C#, com um script principal, `InvasaoZumbi.cs`, em um objeto `GameManager` na `MainScene`.
- **Física 2D:** Rigidbody2D e colisores, com colisão nas paredes e objetos do mapa.
- **Efeitos:** partículas de sangue, suprimentos e golpes, clarão do tiro e tremor de câmera.
- **Interface:** menu, HUD, cutscenes e tela final desenhados por código.
- **Publicação:** build WebGL no itch.io.

## Estrutura do repositório

```
Assets/
  Scenes/MainScene.unity   cena principal
  Scripts/InvasaoZumbi.cs  script do jogo
  Sprites/                 personagens, zumbis e cenário
Packages/
ProjectSettings/
```

## Créditos

Trabalho desenvolvido por Sostenes, do curso de Jogos Digitais da UNEB.

Sprites, personagens e mapa: pacote ZombieRural, fornecido pelo professor para a prova prática.
