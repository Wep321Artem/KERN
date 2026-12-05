FROM python:3.12-slim

WORKDIR /app

COPY requirements.txt .
RUN pip install --no-cache-dir -r requirements.txt

COPY certs ./certs
COPY lint_max_bot ./lint_max_bot

ENV MAX_UPDATES_MODE=webhook \
    MAX_ROOT_CA_PATH=/app/certs/russian_trusted_root_ca.pem \
    MAX_WEBHOOK_HOST=0.0.0.0 \
    MAX_WEBHOOK_PORT=8080

EXPOSE 8080

CMD ["python", "-m", "lint_max_bot"]
