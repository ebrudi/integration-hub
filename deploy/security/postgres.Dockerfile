# Rebuild the privilege-drop helper with a patched, pinned Go toolchain.
# The PostgreSQL major and its data directory format remain 17.
FROM scratch AS xmlpatch
ADD --checksum=sha256:8b37229c4761cf0eef5089045283526ef43bf335073050515010d34a313186ed https://dl-cdn.alpinelinux.org/alpine/v3.24/main/x86_64/libxml2-2.13.9-r3.apk /libxml2.apk

FROM golang:1.27.4-alpine@sha256:70bd7ddea8b6cbe5d6943cde279d6b67feb10cc924fb9100d1d8757c1575b280 AS gosu
ADD --checksum=sha256:207a2045e890d3ca3326027c5f585733085960b401a49dbc00e3bb628c054cf8 https://github.com/tianon/gosu/archive/refs/tags/1.20.tar.gz /tmp/gosu.tar.gz
RUN mkdir /src && tar -xzf /tmp/gosu.tar.gz -C /src --strip-components=1
WORKDIR /src
RUN CGO_ENABLED=0 GOTOOLCHAIN=local GOFLAGS=-mod=readonly go build -trimpath -ldflags="-s -w -X main.version=1.20" -o /out/gosu .

FROM postgres:17.12-alpine@sha256:f9cf3e1f0066f0eb0c48707d864f0ac5941e9ff454a072077d97a4d278d07d73
RUN --mount=from=xmlpatch,source=/libxml2.apk,target=/tmp/libxml2.apk,readonly \
    test "$(apk --print-arch)" = "x86_64" && apk verify /tmp/libxml2.apk && apk add --no-network /tmp/libxml2.apk
COPY --from=gosu --chmod=0755 /out/gosu /usr/local/bin/gosu
COPY --from=gosu /src/LICENSE /usr/share/doc/integrationhub-gosu/LICENSE-gosu
COPY --from=gosu /usr/local/go/LICENSE /usr/share/doc/integrationhub-gosu/LICENSE-go
COPY --from=gosu /go/pkg/mod/github.com/moby/sys/user@v0.4.1/LICENSE /usr/share/doc/integrationhub-gosu/LICENSE-moby-user
COPY --from=gosu /go/pkg/mod/golang.org/x/sys@v0.1.0/LICENSE /usr/share/doc/integrationhub-gosu/LICENSE-x-sys
