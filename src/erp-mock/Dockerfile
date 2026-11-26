FROM python:3.13.12-alpine
WORKDIR /app
COPY server.py .
COPY health.py .
USER 10001:10001
EXPOSE 8080
HEALTHCHECK --interval=10s --timeout=3s CMD python health.py
CMD ["python", "server.py"]
