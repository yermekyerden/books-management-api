#!/usr/bin/env bash

set -euo pipefail

: "${IMAGE_URI:?Missing image URI}"
: "${AWS_REGION:?Missing AWS region}"
: "${AWS_SQS_QUEUE_URL:?Missing SQS queue URL}"

container_name="books-management-api"
previous_container="${container_name}-previous"

registry="${IMAGE_URI%%/*}"
repository="${IMAGE_URI%:*}"

health_url="http://127.0.0.1:8080/health"
health_timeout_seconds=60
health_interval_seconds=2

rollback_required=false

# Prevent overlapping deployments on the same instance.
exec 9>/var/lock/books-management-api.lock

if ! flock --nonblock 9; then
    echo "Another API deployment is already running."
    exit 1
fi

container_exists() {
    docker container inspect "$1" >/dev/null 2>&1
}

wait_for_health() {
    local deadline=$((SECONDS + health_timeout_seconds))

    while ((SECONDS < deadline)); do
        if curl --fail --silent --max-time 2 "$health_url" >/dev/null; then
            return 0
        fi

        sleep "$health_interval_seconds"
    done

    return 1
}

restore_previous_container() {
    if container_exists "$container_name"; then
        docker rm --force "$container_name" || return 1
    fi

    if ! container_exists "$previous_container"; then
        echo "No previous container is available."
        return 1
    fi

    docker rename "$previous_container" "$container_name" || return 1
    docker start "$container_name" || return 1

    wait_for_health
}

handle_exit() {
    local exit_code=$?

    trap - EXIT

    if ((exit_code != 0)) && [[ "$rollback_required" == true ]]; then
        echo "Deployment failed. Attempting rollback."

        docker logs --tail 100 "$container_name" 2>&1 || true

        if restore_previous_container; then
            echo "Previous API container restored successfully."
        else
            echo "Rollback failed or no previous container exists." >&2
        fi
    fi

    exit "$exit_code"
}

trap handle_exit EXIT
trap 'exit 130' INT
trap 'exit 143' TERM

cleanup_images() {
    local current_image=""
    local previous_image=""
    local images
    local image

    if container_exists "$container_name"; then
        current_image=$(docker inspect \
            --format '{{.Config.Image}}' "$container_name") || return 1
    fi

    if container_exists "$previous_container"; then
        previous_image=$(docker inspect \
            --format '{{.Config.Image}}' "$previous_container") || return 1
    fi

    images=$(docker image ls "$repository" \
        --format '{{.Repository}}:{{.Tag}}') || return 1

    while IFS= read -r image; do
        if [[ -z "$image" || "$image" == *":<none>" ]]; then
            continue
        fi

        if [[ "$image" == "$current_image" ||
              "$image" == "$previous_image" ||
              "$image" == "$IMAGE_URI" ]]; then
            continue
        fi

        docker image rm "$image" || {
            echo "Could not remove obsolete image: $image" >&2
        }
    done <<< "$images"
}

pull_image() (
    # Keep temporary ECR credentials outside the default Docker config.
    DOCKER_CONFIG=$(mktemp -d)
    export DOCKER_CONFIG

    trap 'rm -rf "$DOCKER_CONFIG"' EXIT

    aws ecr get-login-password --region "$AWS_REGION" |
        docker login --username AWS --password-stdin "$registry"

    docker pull "$IMAGE_URI"

    docker logout "$registry"
)

docker info >/dev/null

# Recover from a previously interrupted deployment if necessary.
if container_exists "$previous_container"; then
    if ! container_exists "$container_name" || ! wait_for_health; then
        echo "Recovering previous container."

        restore_previous_container
    fi
fi

# Reclaim obsolete images before downloading the new image.
cleanup_images || echo "Image cleanup incomplete." >&2

pull_image

# Preserve the existing container for rollback.
if container_exists "$container_name"; then
    if container_exists "$previous_container"; then
        docker rm "$previous_container"
    fi

    docker rename "$container_name" "$previous_container"
    rollback_required=true

    docker stop "$previous_container"
fi

rollback_required=true

docker run --detach \
    --name "$container_name" \
    --restart unless-stopped \
    --pull never \
    --publish 127.0.0.1:8080:8080 \
    --log-opt max-size=10m \
    --log-opt max-file=3 \
    --env AWS_REGION="$AWS_REGION" \
    --env Sqs__QueueUrl="$AWS_SQS_QUEUE_URL" \
    "$IMAGE_URI"

if ! wait_for_health; then
    echo "API health check failed." >&2
    exit 1
fi

rollback_required=false

echo "API deployment completed successfully."

cleanup_images || echo "Image cleanup incomplete." >&2
