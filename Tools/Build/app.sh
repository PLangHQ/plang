# Sourced by the measure scripts. A measure builds in a lasting app outside the repo, one per job that runs at once, so
# the decider's key is asked of the vault once per app: plang saves it in the app's own .data, which is never read,
# copied or removed here. Each run clears the app's goals and .build from the run before; the caller's folder gets the
# goals' builds back to judge and keep.
export PATH=$HOME/.claude/keys/getsecret/bin:$PATH
export APPS=${APPS:-$HOME/builder-apps}

# app_build <folder with the goals> <log folder> <plang build args…>   (SLOT picks the app, 0 when unset)
app_build() {
  local src=$1 log=$2; shift 2
  local app="$APPS/${SLOT:-0}"
  mkdir -p "$app"
  app_clear "$app"
  (cd "$src" && find . -name '*.goal' -not -path './.data/*' -exec cp --parents {} "$app/" \;)
  (cd "$app" && "$PLANG" build "$@" </dev/null 2>"$log/err.txt" >"$log/out.txt")
  local try
  for try in 1 2 3 4 5 6 7 8; do
    grep -q 'no one gave one' "$log/out.txt" || break
    # this app holds no key yet: hand it the key once, which it saves
    app_clear "$app"
    (cd "$src" && find . -name '*.goal' -not -path './.data/*' -exec cp --parents {} "$app/" \;)
    (cd "$app" && getsecret typesafe_api_key | "$PLANG" build "$@" 2>"$log/err.txt" >"$log/out.txt"
      s=${PIPESTATUS[0]}; [ "$s" = 0 ] || echo "$(date +%H:%M:%S) getsecret exit $s" >> "$log/vault.log")
    sleep $((5 + RANDOM % 15))
  done
  (cd "$app" && find . -path '*/.build/*' -type f -not -path './.data/*' -exec cp --parents {} "$src/" \;)
}

app_clear() {
  # (-delete turns -prune off, so .data is left out by path)
  find "$1/" -type f \( -name '*.goal' -o -path '*/.build/*' \) -not -path '*/.data/*' -delete
}
