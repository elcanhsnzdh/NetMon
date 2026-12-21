# Güncel net-snmp (5.9): SHA-2 kimlik doğrulama ve AES-192/256 gizliliğini de sınamak için.
FROM debian:bookworm-slim
RUN apt-get update && apt-get install -y --no-install-recommends snmpd && rm -rf /var/lib/apt/lists/*
ENTRYPOINT ["/usr/sbin/snmpd"]
