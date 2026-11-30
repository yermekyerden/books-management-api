#!/usr/bin/env bash

set -euo pipefail

: "${IMAGE_URI:?Missing image URI}"
: "${AWS_REGION:?Missing AWS region}"

instance_id=$(aws cloudformation describe-stacks \
    --stack-name sunrise-sprint-compute \
    --query "Stacks[0].Outputs[?OutputKey=='ApiInstanceId'].OutputValue | [0]" \
    --output text)

if [[ ! "$instance_id" =~ ^i-[0-9a-f]+$ ]]; then
    echo "Unable to resolve API instance ID." >&2
    exit 1
fi

echo "Deployment target: $instance_id"

delivery_timeout_seconds=120
execution_timeout_seconds=600
verification_grace_seconds=60
poll_interval_seconds=5

verification_timeout_seconds=$((
    delivery_timeout_seconds +
    execution_timeout_seconds +
    verification_grace_seconds
))

script_directory=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)

parameters=$(jq -n \
    --arg image "$IMAGE_URI" \
    --arg region "$AWS_REGION" \
    --arg executionTimeout "$execution_timeout_seconds" \
    --rawfile script "$script_directory/deploy-api.sh" \
    '{
        commands: [
            ("export IMAGE_URI=" + ($image | @sh)),
            ("export AWS_REGION=" + ($region | @sh)),
            ("exec bash -s <<\"DEPLOY_SCRIPT\"\n" + $script + "\nDEPLOY_SCRIPT")
        ],
        executionTimeout: [$executionTimeout]
    }')

command_id=$(aws ssm send-command \
    --instance-ids "$instance_id" \
    --document-name AWS-RunShellScript \
    --comment "Deploy Books Management API" \
    --timeout-seconds "$delivery_timeout_seconds" \
    --parameters "$parameters" \
    --query Command.CommandId \
    --output text)

echo "SSM command ID: $command_id"

error_file=$(mktemp)

trap 'rm -f "$error_file"' EXIT

deadline=$((SECONDS + verification_timeout_seconds))
previous_status=""

while ((SECONDS < deadline)); do
    remaining_seconds=$((deadline - SECONDS))
    request_timeout_seconds=20

    if ((remaining_seconds < request_timeout_seconds)); then
        request_timeout_seconds=$remaining_seconds
    fi

    if invocation=$(timeout "${request_timeout_seconds}s" \
        aws ssm get-command-invocation \
        --command-id "$command_id" \
        --instance-id "$instance_id" \
        --output json 2>"$error_file"); then

        status=$(jq -r '.Status' <<< "$invocation")

        if [[ "$status" != "$previous_status" ]]; then
            echo "Deployment status: $status"
            previous_status="$status"
        fi

        case "$status" in
            Pending|InProgress|Delayed|Cancelling)
                ;;
            Success)
                jq -r '.StandardOutputContent, .StandardErrorContent' \
                    <<< "$invocation"

                if [[ -n "${GITHUB_STEP_SUMMARY:-}" ]]; then
                    echo "Deployed image: $IMAGE_URI" \
                        >> "$GITHUB_STEP_SUMMARY"
                fi

                exit 0
                ;;
            *)
                jq -r '.StandardOutputContent, .StandardErrorContent' \
                    <<< "$invocation"

                exit 1
                ;;
        esac
    else
        request_exit_code=$?

        if ((request_exit_code != 124)) &&
            ! grep -q InvocationDoesNotExist "$error_file"; then
            cat "$error_file" >&2
            exit 1
        fi
    fi

    sleep "$poll_interval_seconds"
done

echo "Deployment verification timed out." >&2
echo "Inspect SSM command $command_id before retrying." >&2

exit 1
