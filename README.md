# Alertes Mobiles

## Description du projet

Ce projet contient deux parties :
- Un API web REST destiné à rouler sur un serveur Linux, qui émet les alarmes en temps réel aux clients connectés via Server-Sent Events (SSE). Principe : « connecté = destinataire » — pas d'inscription, pas de persistance, pas de reprise des alarmes manquées.
- Un client Android, développé avec .NET MAUI en C#, qui ouvre un flux SSE pour recevoir les alarmes et qui transmet une alarme à partir d'un client vers tous les autres clients connectés au clic d'un bouton.

Le périmètre est limité au réseau local et au temps réel pur ; le backlog détaillé du serveur est dans `docs/stories-serveur.md` et le backlog détaillé du client Android est dans `docs/stories-client-android.md`. 

Le serveur écoute en HTTP pour l'usage prévu sur le réseau local; aucun certificat HTTPS n'est requis par défaut. Pour une exposition hors du réseau local, configurez TLS au niveau d'un proxy inverse. Les flux SSE envoient un commentaire keep-alive toutes les 15 secondes par défaut; l'intervalle peut être modifié avec la configuration `Sse:HeartbeatIntervalSeconds`.

Les assemblies .NET produites par le serveur et le client Android sont signées avec une signature de nom fort. Cette signature d'assembly est distincte de la signature des artefacts de déploiement (par exemple APK).
