# Torneios, contas e atualizações

## Estado do protótipo

- A tela aceita um ID de conta numérico com 1 a 4 dígitos e abre um formulário de organização local.
- Publicar torneios fica desativado. O cliente não pode decidir privilégios administrativos.
- Nickname com gradiente animado e distorção glitch é apenas visual e local.
- O verificador e a página de releases ainda não estão conectados porque o projeto não tem repositório remoto/release configurado.

## Arquitetura proposta

- ASP.NET Core API no Railway para identidade, torneios, inscrições, resultados e lista de organizadores.
- PostgreSQL no Railway para contas, torneios, vagas, inscrições e auditoria.
- O ID curto identifica a conta; autenticação por sessão/token e autorização por função são verificadas na API. A lista de administradores não fica no cliente Unity.
- Builds Windows são publicadas como assets de GitHub Releases. O cliente consulta a versão pública da API/releases e abre a página oficial de release para baixar e instalar manualmente. O banco não distribui executáveis.
- O instalador/release informa versão, URL, hash SHA-256 e notas. Atualização automática ou elevação de privilégios não faz parte deste fluxo.

## Próximos bloqueios

1. Criar o repositório GitHub privado e configurar `owner/repository`.
2. Configurar autenticação da conta e cadastrar organizadores no backend, sem usar o ID como senha.
3. Implantar a API e PostgreSQL no Railway; definir migrações, regras de torneio e expiração de inscrições.
4. Configurar URL da API e URL de Releases no cliente.
5. Validar a tela e o fluxo com partidas reais antes de ativar publicação de torneios.
