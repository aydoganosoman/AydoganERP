# Dokploy: RabbitMQ kurulumu

RabbitMQ, Dokploy'da **Compose** servisi olarak çalışır. WebAPI ona `dokploy-network` üzerinden bağlanır.

## Compose dosyası

```yaml
services:
  rabbitmq:
    image: rabbitmq:4.1-management
    hostname: rabbitmq
    restart: unless-stopped
    networks:
      - dokploy-network
    environment:
      - RABBITMQ_DEFAULT_USER=${RABBITMQ_DEFAULT_USER}
      - RABBITMQ_DEFAULT_PASS=${RABBITMQ_DEFAULT_PASS}
      - RABBITMQ_SERVER_ADDITIONAL_ERL_ARGS=-rabbit log_levels [{connection,error},{default,error}] disk_free_limit ${RABBITMQ_DISK_FREE_LIMIT}
    volumes:
      - rabbitmq-data:/var/lib/rabbitmq
    expose:
      - 15672
      - 5672
networks:
  dokploy-network:
    name: dokploy-network
    external: true
volumes:
  rabbitmq-data: {}
```

## İlk kurulum: virtual host

Compose dosyası `aydoganerp` virtual host'unu oluşturmaz. Boş bir volume ile yapılan her kurulumdan sonra sunucuda bir kez çalıştırın:

```bash
docker exec $(docker ps -qf name=coreinfra-rabbitmq-7xnhdr) rabbitmqctl add_vhost aydoganerp
```

```bash
docker exec $(docker ps -qf name=coreinfra-rabbitmq-7xnhdr) sh -c 'rabbitmqctl set_permissions -p aydoganerp "$RABBITMQ_DEFAULT_USER" ".*" ".*" ".*"'
```

`coreinfra-rabbitmq-7xnhdr` Dokploy'un verdiği compose proje adıdır. Servis yeniden oluşturulursa değişebilir.

## WebAPI ortam değişkenleri

```
RabbitMq__Host=rabbitmq
RabbitMq__Port=5672
RabbitMq__VirtualHost=aydoganerp
RabbitMq__Username=<RABBITMQ_DEFAULT_USER ile aynı>
RabbitMq__Password=<RABBITMQ_DEFAULT_PASS ile aynı>
```

## Sık görülen hata

`BrokerUnreachableException` / `Name or service not known`: `RabbitMq__Host` değerine compose proje adı (`coreinfra-rabbitmq-7xnhdr`) yazılmıştır. Bu ad DNS'te çözülmez; compose içindeki servis adı olan `rabbitmq` kullanılmalıdır.
