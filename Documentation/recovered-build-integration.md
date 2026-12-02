# Integração da exportação recuperada

O protótipo com pista geométrica foi substituído por uma camada offline que carrega as cenas de fase do projeto AssetRipper. A implementação atual está em `Assets/Scripts/LegacyPrototype.cs`.

## Arquivos locais necessários

O código procura o prefab local do personagem em `Assets/Resources/StumbleLegacy/PlayerTile.prefab` e a logo em `Assets/Resources/StumbleLegacy/BrandLogo.png`. As cenas de fase são as cenas `level*.unity` da exportação e precisam estar no Build Settings. Esses arquivos recuperados não são distribuídos por este repositório público.

Preserve a exportação original. Integre e teste somente em uma cópia de trabalho. O código novo usa as fases recuperadas, desativa comportamentos serializados da cena para a camada offline e não se conecta aos serviços oficiais. A simulação de partida, bots, torneios, ranking e autorização continua local/demonstrativa; o painel não concede permissão administrativa só com o ID.

## Compatibilidade e limites

O código mantém caminhos de API para Unity 2019.4 e Unity 6. A validação do projeto completo depende das DLLs, shaders, referências e cenas presentes na cópia local AssetRipper. A exportação recupera assets e metadados, mas não o código-fonte original IL2CPP.

Não envie assets proprietários recuperados ao GitHub público sem autorização de redistribuição. Este repositório contém somente código independente e arquivos fornecidos para o projeto.

## Verificação

O projeto recuperado importou no Unity 6.6.7f1 e o batch mode compilou os scripts sem erro no ciclo final. A build Windows local foi tentada duas vezes, mas não gerou EXE: o Unity Editor encerrou com crash nativo durante o processamento de shaders (`UnityShaderCompiler`). A execução em modo gráfico ainda precisa ser validada, assim como o fluxo visual/jogável. Não use o sucesso de compilação de scripts como confirmação de que o jogo está funcional.

## Unity Build Automation — 2026-12-01

O alvo anterior `Default Windows desktop 64-bit` permanecia associado a ferramentas de build removidas pela Unity. O painel mostra o aviso para atualizar a versão e reativar o alvo; sua janela de build apresentou controles indisponíveis.

Foi criado no projeto Unity Cloud `Cracker2022` um alvo separado, `Stumble Legacy Windows 64-bit`, para Windows 64-bit, branch `main`, com Unity em auto-detecção e a opção de usar a versão mais próxima habilitada (a revisão indicou `Always Use Latest 6000.x`). O alvo antigo foi mantido intacto. A página de edição do alvo novo também exibiu “This platform is not supported”, embora sua janela de build listasse as opções de branch e Build habilitadas.

A build não foi iniciada. O painel indicou máquina Windows Micro (8 vCPU, 16 GB RAM) a US$ 0,02/minuto. É necessário definir/confirmar o limite de gasto antes de iniciar a execução. Nenhum artefato novo ou resultado de build foi produzido neste passo.

O código e a integração recuperada já estão na branch pública `main`; o alvo novo aponta para essa branch. Assets proprietários da exportação AssetRipper continuam fora do repositório.

### Execução #1 (2026-12-01)

A tentativa da build Windows 64-bit foi aceita no alvo `Stumble Legacy Windows 64-bit`, usando Unity 6000.3.29f1 e Windows Micro (8 vCPU, 16 GB). O job permanece em `Sent to Builder` / `Waiting for commit ID`; `Last commit` está vazio, não há log de build nem tempo faturável exibido ainda. O painel de Source control mostra GitHub selecionado, mas o campo Personal Access Token vazio e o repositório desabilitado até autorizar a conexão. Isso explica por que o job ainda não obteve o commit e requer autorização manual do usuário no painel do UBA.

### Diagnóstico e correção da build #1

O job concluiu com falha na compilação C# no Unity 6000.3.29f1. Erro exato: `Assets\Scripts\LegacyPrototype.cs(188,37): error CS1503: Argument 1: cannot convert from 'UnityEngine.FindObjectsInactive' to 'UnityEngine.FindObjectsSortMode'`. A chamada usava uma sobrecarga incompatível com a API dessa versão.

A chamada em `FindMany<T>()` foi alterada para `FindObjectsByType<T>(FindObjectsSortMode.None)` no commit `300f3fe1756d27602e058c23924dbe2050c55605`. A compilação local no Unity 6000.6.7f1 concluiu com `Tundra build success`; registrou avisos de obsolescência dessa sobrecarga na versão 6000.6. A verificação final é uma nova build no UBA, configurado para Unity 6000.3.29f1.

A build #1 não gerou executável: encerrou após o erro de compilação. O log registra 2m03s de tempo faturável em Windows Micro e nenhum tamanho de artefato.
