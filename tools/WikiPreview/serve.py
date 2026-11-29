"""Aperçu local du wiki : sert docs/wiki comme le ferait l'onglet Wiki de GitHub.

Lancement, depuis la racine du dépôt :

    python tools/WikiPreview/serve.py          # http://localhost:8765
    python tools/WikiPreview/serve.py 9000     # autre port

Une adresse sans extension (/, /Bureau-à-distance) renvoie la page d'aperçu,
qui charge la page .md correspondante, le menu latéral et le pied de page.
Tout le reste (.md, images) vient de docs/wiki. Les liens des pages
s'écrivent donc comme sur GitHub, sans extension, et fonctionnent tels quels.
Le serveur n'écoute que sur ce poste et relit les fichiers à chaque requête :
une page modifiée s'affiche en rechargeant le navigateur.
"""

import http.server
import pathlib
import sys
import urllib.parse

HERE = pathlib.Path(__file__).resolve().parent
WIKI = HERE.parent.parent / "docs" / "wiki"
VIEWER = HERE / "index.html"


class Handler(http.server.SimpleHTTPRequestHandler):
    def __init__(self, *args, **kwargs):
        super().__init__(*args, directory=str(WIKI), **kwargs)

    def do_GET(self):
        path = urllib.parse.urlsplit(self.path).path
        last = path.rsplit("/", 1)[-1]
        if "." not in last:
            body = VIEWER.read_bytes()
            self.send_response(200)
            self.send_header("Content-Type", "text/html; charset=utf-8")
            self.send_header("Content-Length", str(len(body)))
            self.end_headers()
            self.wfile.write(body)
            return
        super().do_GET()

    def end_headers(self):
        self.send_header("Cache-Control", "no-store")
        super().end_headers()

    def guess_type(self, path):
        if str(path).endswith(".md"):
            return "text/markdown; charset=utf-8"
        return super().guess_type(path)

    def log_message(self, format, *args):
        pass


def main():
    port = int(sys.argv[1]) if len(sys.argv) > 1 else 8765
    server = http.server.ThreadingHTTPServer(("127.0.0.1", port), Handler)
    print(f"Aperçu du wiki : http://localhost:{port}  (Ctrl+C pour arrêter)", flush=True)
    try:
        server.serve_forever()
    except KeyboardInterrupt:
        pass


if __name__ == "__main__":
    main()
