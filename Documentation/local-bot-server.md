# Servidor local de bots

O simulador é um serviço HTTP em Python, limitado a `127.0.0.1:8765`. Ele mantém salas em memória, cria códigos de seis dígitos, preenche vagas com bots determinísticos e avança uma corrida simulada quando consultado. Fechar o processo limpa as salas.

## Iniciar

No Windows, execute `tools/start_local_bot_server.ps1`. O menu Unity também funciona sem o servidor; a criação da sala mostra uma mensagem de conexão quando ele estiver parado.

## Rotas

- `GET /health` — estado do servidor.
- `POST /rooms` — JSON: `max_players`, `rounds`, `fill_bots`, `map`.
- `POST /rooms/{code}/start` — começa a corrida simulada.
- `GET /rooms/{code}` — consulta bots, progresso e qualificados.

Este serviço é só para desenvolvimento local. Não oferece autenticação, persistência, relay, sincronização de física ou proteção contra trapaça; não deve ser exposto à rede. Para multiplayer real, o próximo passo é escolher e configurar o stack de netcode/servidor dedicado.
