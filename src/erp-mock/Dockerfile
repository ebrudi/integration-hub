FROM python:3.13.18-alpine@sha256:9ef1a599f863231c3d91e941389bfdc4a2d6070557243d54df1a4e57015b960e
# Runtime is immutable and uses only stdlib; do not ship unused vulnerable installers.
RUN python -m pip uninstall --yes pip && python -c "import shutil,sysconfig; shutil.rmtree(sysconfig.get_path('stdlib')+'/ensurepip')"
WORKDIR /app
COPY server.py .
COPY health.py .
COPY THIRD_PARTY_NOTICES.md /app/THIRD_PARTY_NOTICES.md
USER 10001:10001
EXPOSE 8080
HEALTHCHECK --interval=10s --timeout=3s CMD python health.py
CMD ["python", "server.py"]
