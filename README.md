algo simples para uma entrevista

# Conference Scheduler

Lê um arquivo `.txt` com palestras e organiza em trilhas com sessões de manhã e tarde.

## Como usar

Coloque as palestras em um arquivo `.txt`, uma por linha:

```
Writing Fast Tests Against Enterprise .Net 60min
Overdoing it in Python 45min
Python for .Net Developers relâmpago
```

Depois rode:

```bash
dotnet run                        
dotnet run -- outra-lista.txt     # ou passe o arquivo
```

## Regras

- Manhã: 09:00 até 12:00
- Tarde: 13:00 até 17:00
- Networking: entre 16:00 e 17:00, logo após a última palestra do dia
- `relâmpago` = 5 minutos
- Se as palestras não couberem em uma trilha, o programa cria outra automaticamente