FROM python:3.13.18-alpine@sha256:9ef1a599f863231c3d91e941389bfdc4a2d6070557243d54df1a4e57015b960e AS dependencies
WORKDIR /app
COPY requirements.txt .
# Native dependencies must have wheels; pyftpdlib publishes a pure-Python sdist.
RUN pip install --only-binary=cryptography,bcrypt,cffi,pynacl --no-cache-dir --prefix=/install -r requirements.txt
FROM python:3.13.18-alpine@sha256:9ef1a599f863231c3d91e941389bfdc4a2d6070557243d54df1a4e57015b960e
# Dependency installation stays in the build stage; runtime never installs packages.
RUN python -m pip uninstall --yes pip && python -c "import shutil,sysconfig; shutil.rmtree(sysconfig.get_path('stdlib')+'/ensurepip')"
WORKDIR /app
COPY --from=dependencies /install /usr/local
COPY server.py .
COPY THIRD_PARTY_NOTICES.md .
RUN mkdir -p /run/protocol-secrets /run/protocol-trust /run/protocol-keys /data/files /data/private && chown -R 10001:2000 /run/protocol-secrets /run/protocol-trust /run/protocol-keys /data
USER 10001:2000
EXPOSE 8080 2121 2222
HEALTHCHECK --interval=10s --timeout=3s --start-period=20s CMD python -c "import urllib.request; urllib.request.urlopen('http://localhost:8080/health',timeout=2)"
CMD ["python","-u","server.py"]
