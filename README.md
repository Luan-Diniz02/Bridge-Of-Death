# Bridge of Death: Sobreviva ou Morra Tentando

[![Versão](https://img.shields.io/badge/Vers%C3%A3o-3.0-purple.svg)]()
[![Unity](https://img.shields.io/badge/Unity-6000.3.25f1-lightgrey.svg)](https://unity.com/)
[![C#](https://img.shields.io/badge/C%23-Programming-blue.svg)](https://docs.microsoft.com/en-us/dotnet/csharp/)
[![URP](https://img.shields.io/badge/Render%20Pipeline-URP-orange.svg)](https://unity.com/srp/universal-render-pipeline)
[![Plataforma](https://img.shields.io/badge/Plataforma-Windows%20%7C%20Linux-green.svg)]()

> [Apresentação visual do projeto (Gamma)](https://gamma.app/docs/Bridge-of-Death-Sobreviva-ou-Morra-Tentando-8j71j6iu8nrmypj)

<p align="center">
  <img src="docs/gif/gameplay.gif" alt="Gameplay de Bridge of Death" width="760" />
</p>

## Sobre o Projeto
**Bridge of Death** é um *infinite runner* 3D de sobrevivência em 3 faixas para desktop (Windows e Linux), com suporte a **Single Player** e **Multijogador Local (Split-Screen Vertical)**. Ambientado na Ponte São Félix durante um surto viral em 2026, o jogo desafia os jogadores a percorrerem a maior distância possível sob clima e horário dinâmicos, desviando de obstáculos variados e hordas de zumbis em velocidade progressiva.

## Funcionalidades
* **Single Player:** corrida infinita com registro persistente de recorde de distância e feedback visual ao superar a melhor marca.
* **Multijogador Local (Split-Screen):** dois jogadores disputam lado a lado em pistas paralelas com ondas independentes, seleção individual de personagem e regra *Last Man Standing* (vence quem alcançar a maior distância).
* **Movimentação e Obstáculos:** corrida em 3 faixas com pulo, *slide* com redução de altura e *fast-fall* no ar para superar barreiras baixas, vigas suspensas, muros altos e zumbis que desviam de obstáculos.
* **Coletáveis e Power-ups:** fileiras e arcos de moedas para a Loja, **Coração** (recupera vida), **Escudo** (invencibilidade temporária e eliminação de zumbis por contato) e **Speed-up** (aceleração temporária).
* **Ciclo Dinâmico de Clima e Horário:** transição contínua entre Noite Chuvosa, Amanhecer, Dia Claro, Entardecer e Tempestade Nublada, ajustando iluminação, neblina, chuva e postes da ponte.
* **Loja de Personagens e Configurações:** três sobreviventes com atributos distintos (**Diniz**, **Frank** e **Saulo**), preview 3D na ponte e ajustes persistentes de vídeo, áudio e contador de FPS.

## Controles

| Ação | Jogador 1 | Jogador 2 (Split-Screen) |
| :--- | :--- | :--- |
| **Esquerda** | `A` ou Gamepad 1 (`Stick` / `D-Pad`) | `←` ou Gamepad 2 (`Stick` / `D-Pad`) |
| **Direita** | `D` ou Gamepad 1 (`Stick` / `D-Pad`) | `→` ou Gamepad 2 (`Stick` / `D-Pad`) |
| **Pular** | `W` ou Gamepad 1 (`↑`) | `↑` ou Gamepad 2 (`↑`) |
| **Deslizar / Fast-Fall** | `S` ou Gamepad 1 (`↓`) | `↓` ou Gamepad 2 (`↓`) |

*Ambos os jogadores podem dividir o mesmo teclado (`WASD` + Setas). Com apenas um Gamepad conectado, o Jogador 2 pode usá-lo em paralelo às setas.*

## Capturas de Tela

| Menu Inicial | Modo Multijogador |
| :---: | :---: |
| <img src="docs/screenshots/menu-bridge.jpg" alt="Menu Inicial" width="420" /> | <img src="docs/screenshots/multiplayer-splitscreen.jpg" alt="Modo Multijogador" width="420" /> |

| Loja de Personagens | Configurações |
| :---: | :---: |
| <img src="docs/screenshots/menu-store.jpg" alt="Loja de Personagens" width="420" /> | <img src="docs/screenshots/settings.jpg" alt="Configurações" width="420" /> |

<details>
<summary>Ver mais capturas (Fim de Partida e Ciclo de Clima e Horário)</summary>
<br/>

| Noite Chuvosa | Amanhecer |
| :---: | :---: |
| <img src="docs/screenshots/clima/Image%20Sequence_013_0000.jpg" alt="Noite Chuvosa" width="420" /> | <img src="docs/screenshots/clima/Image%20Sequence_014_0000.jpg" alt="Amanhecer" width="420" /> |

| Dia Claro | Entardecer |
| :---: | :---: |
| <img src="docs/screenshots/clima/Image%20Sequence_015_0000.jpg" alt="Dia Claro" width="420" /> | <img src="docs/screenshots/clima/Image%20Sequence_016_0000.jpg" alt="Entardecer" width="420" /> |

| Tempestade Nublada | Fim de Partida |
| :---: | :---: |
| <img src="docs/screenshots/clima/Image%20Sequence_017_0000.jpg" alt="Tempestade Nublada" width="420" /> | <img src="docs/screenshots/level-completed.jpg" alt="Fim de Partida" width="420" /> |

</details>

## Arquitetura e Destaques Técnicos

### Stack
* **Unity (`6000.3.25f1`) + C#:** engine principal e lógica de gameplay.
* **URP (Universal Render Pipeline):** renderização 3D com SRP Batcher, GPU Instancing e shader customizado de crossfade de Cubemap (`SkyboxBlendedCubemap.shader`).
* **Unity Input System & Cinemachine:** controles simultâneos em teclado/gamepad e câmeras independentes via `OutputChannels` no Split-Screen.
* **TextMeshPro, UGUI & AudioMixer:** interface responsiva, atualização de HUD sem alocação (`SetText`) e mixagem separada de música e SFX.
* **Unity Test Framework (EditMode):** validação automatizada de regras de partida, persistência de recordes, *Floating Origin*, ciclo climático e navegabilidade dos padrões.
* **Pipeline de Assets:** personagens modelados com Meshy AI / Tripo 3D, otimizados no Blender (`18k–21k` triângulos) e animados via Mixamo.

### Decisões de Engenharia
* **Ponte Modular e Floating Origin:** reciclagem circular de segmentos da ponte (`BridgeChunk` / `BridgeChunk_Arch`) combinada ao reposicionamento periódico de coordenadas a cada `500m`, eliminando perda de precisão de ponto flutuante sem afetar distância nem suavidade das câmeras.
* **Object Pooling Zero-GC e Performance:** pooling genérico com pré-aquecimento (`EnsurePrewarmed`), cache de componentes por instância, `Physics.RaycastNonAlloc` na IA de desvio dos zumbis e GPU Instancing nos materiais repetidos.
* **Composição no Jogador:** `PlayerController` atua como fachada enxuta coordenando componentes de responsabilidade única (`PlayerMovement`, `PlayerHealth`, `PlayerPowerUps` e `PlayerInputHandler`), com *Jump Buffer*, *Coyote Time* e detecção por borda de subida por eixo.
* **Atmosfera e Áudio Dinâmicos:** interpolação contínua de luz direcional, neblina linear, chuva, postes e crossfade de Cubemap por distância percorrida; variação dinâmica de pitch em zumbis, obstáculos, combo de moedas e passos proporcionais à velocidade.
* **Geração Procedural Orientada a Dados:** padrões de ondas em `ScriptableObject` com espelhamento de faixas, gap dinâmico por velocidade e teste automatizado garantindo rota transitável em todas as ondas.

## Como Executar

### Jogar (Build Compilada)
1. Baixe o pacote da versão mais recente na aba **Releases** do repositório.
2. Extraia o arquivo compactado.
3. Execute o binário:
   * **Windows:** `Bridge-Of-Death.exe`
   * **Linux:** `chmod +x Bridge-Of-Death.x86_64 && ./Bridge-Of-Death.x86_64`

### Desenvolvimento (Unity Editor)
1. Clone o repositório:
   ```bash
   git clone https://github.com/Luan-Diniz02/Bridge-Of-Death.git
   ```
2. Abra o projeto no **Unity Hub** com a versão **Unity `6000.3.25f1`**.
3. Abra `Assets/Scenes/Game.unity` e pressione **Play**.

## Equipe
Desenvolvido na disciplina de **Projetos em Engenharia** da **UNIFESSPA**.
* **Desenvolvedores:** Frank Fábio Santos da Silva, Luan Pereira Diniz e Saulo Gomes Martins.
* **Orientador:** Prof. Manoel Ribeiro Filho.
