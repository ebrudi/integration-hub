FROM python:3.13.12-slim AS dependencies
WORKDIR /app
COPY requirements.txt .
RUN pip install --no-cache-dir --prefix=/install -r requirements.txt
FROM python:3.13.12-slim
WORKDIR /app
COPY --from=dependencies /install /usr/local
COPY server.py .
COPY THIRD_PARTY_NOTICES.md .
RUN mkdir -p /run/protocol-secrets /run/protocol-trust /run/protocol-keys /data/files /data/private && chown -R 10001:2000 /run/protocol-secrets /run/protocol-trust /run/protocol-keys /data
USER 10001:2000
EXPOSE 8080 2121 2222
HEALTHCHECK --interval=10s --timeout=3s --start-period=20s CMD python -c "import urllib.request; urllib.request.urlopen('http://localhost:8080/health',timeout=2)"
CMD ["python","-u","server.py"]
