#!/usr/bin/env bash
set -euo pipefail

api="https://api.render.com/v1/services/${RENDER_SERVICE_ID:?}"
request=(curl --fail-with-body --silent --show-error --max-time 30
  --header "Authorization: Bearer ${RENDER_API_KEY:?}")
deploy_id=$("${request[@]}" --request POST --header 'Content-Type: application/json' \
  --data "$(jq -cn --arg commit "$GITHUB_SHA" '{commitId: $commit}')" \
  "$api/deploys" | jq -er '.id')

echo "Waiting for Render deploy $deploy_id."
for attempt in {1..90}; do
  deploy=$("${request[@]}" "$api/deploys/$deploy_id")
  status=$(jq -er '.status' <<< "$deploy")
  case "$status" in
    live)
      jq -e --arg commit "$GITHUB_SHA" '.commit.id == $commit' <<< "$deploy" >/dev/null
      curl --fail --silent --show-error --max-time 30 --retry 3 \
        "$RENDER_API_ORIGIN/api/health" | jq -e '.status == "ok"'
      exit 0
      ;;
    created|build_in_progress|pre_deploy_in_progress|update_in_progress|queued)
      sleep 10
      ;;
    *)
      echo "::error::Render deploy ended in state $status."
      exit 1
      ;;
  esac
done

echo '::error::Timed out waiting for Render deployment.'
exit 1
