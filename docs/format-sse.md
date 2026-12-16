# Format SSE (Spécifique au Transport)

Bien que ce ne soit pas un "modèle" au sens strict, il est crucial de se rappeler comment les données seront sérialisées pour le SSE. Le serveur doit formater l'alarme en un événement SSE standard.

## Exemple de format de sortie (pour les flux SSE) :
sse
event: alarme
data: {"clientId": "uuid-de-l-émetteur", "message": "Message de l'alarme"}