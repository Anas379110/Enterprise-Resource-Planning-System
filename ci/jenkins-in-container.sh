#!/usr/bin/env bash
# Runs this repo's Jenkinsfile on an ephemeral Jenkins controller (Docker container).
# No persistent server: Jenkins starts, runs the pipeline once, and is removed.
set -euo pipefail
ADMIN_PASS="$(head -c 24 /dev/urandom | base64 | tr -dc 'a-zA-Z0-9')"
WORK="$PWD"
JH="$WORK/ci/.jenkins-home"
INITG="$WORK/ci/.jenkins-init"
mkdir -p "$JH" "$INITG"
# The host daemon must resolve the same workspace path the container uses, so the
# default JENKINS_HOME path /var/jenkins_home must exist on the host too.
sudo ln -sfn "$JH" /var/jenkins_home

# JENKINS_HOME is mounted at the SAME path inside and outside the container so the
# Docker stage's `docker build` (host daemon via mounted socket) sees workspace paths.
cat > "$INITG/01-setup.groovy" <<'GROOVY'
import jenkins.model.*
import hudson.security.*
import jenkins.model.JenkinsLocationConfiguration
def instance = Jenkins.get()
def realm = new HudsonPrivateSecurityRealm(false)
realm.createAccount("admin", System.getenv("ADMIN_PASS"))
instance.setSecurityRealm(realm)
def strategy = new FullControlOnceLoggedInAuthorizationStrategy()
strategy.setAllowAnonymousRead(false)
instance.setAuthorizationStrategy(strategy)
JenkinsLocationConfiguration.get().setUrl("http://localhost:8080/")
instance.save()
GROOVY

docker run -d --name jenkins -u 0 \
  -e ADMIN_PASS="$ADMIN_PASS" \
  -e JAVA_OPTS="-Djenkins.install.runSetupWizard=false" \
  -v "$INITG:/usr/share/jenkins/ref/init.groovy.d:ro" \
  -v "$JH:/var/jenkins_home" \
  -v /var/run/docker.sock:/var/run/docker.sock \
  jenkins/jenkins:lts-jdk17 >/dev/null
trap 'docker rm -f jenkins >/dev/null 2>&1 || true' EXIT

wait_boot() {
  local n="$1"
  for i in $(seq 1 60); do
    if [ "$(docker logs jenkins 2>&1 | grep -c 'Jenkins is fully up and running' || true)" -ge "$n" ]; then return 0; fi
    sleep 5
  done
  echo "Jenkins did not reach boot $n"; docker logs jenkins 2>&1 | tail -30; exit 1
}

echo "Waiting for Jenkins first boot..."
wait_boot 1

echo "Installing pipeline and git plugins..."
docker exec jenkins jenkins-plugin-cli --plugins git workflow-aggregator configuration-as-code >/dev/null
docker restart jenkins >/dev/null
echo "Waiting for Jenkins second boot..."
wait_boot 2

echo "Installing build tools inside the container (dotnet SDK, docker CLI, kubeconform)..."
docker exec -u 0 jenkins bash -c '
  set -e
  apt-get update -qq
  ICU=$(apt-cache search -n "^libicu[0-9]+$" | cut -d" " -f1 | sort -V | tail -1)
  echo "ICU package: $ICU"
  apt-get install -y -qq curl ca-certificates "$ICU"
  curl -fsSL https://download.docker.com/linux/static/stable/x86_64/docker-27.5.1.tgz | tar -xz -C /usr/local/bin --strip-components=1 docker/docker
  docker --version
  curl -fsSL https://dot.net/v1/dotnet-install.sh -o /tmp/dotnet-install.sh
  bash /tmp/dotnet-install.sh --channel 8.0 --install-dir /usr/share/dotnet >/dev/null
  ln -sf /usr/share/dotnet/dotnet /usr/local/bin/dotnet
  curl -fsSL https://github.com/yannh/kubeconform/releases/download/v0.6.7/kubeconform-linux-amd64.tar.gz | tar -xz -C /usr/local/bin kubeconform
  chmod +x /usr/local/bin/kubeconform
  dotnet --version
'

docker exec jenkins bash -c "curl -fsSL -o /tmp/jenkins-cli.jar http://localhost:8080/jnlpJars/jenkins-cli.jar"
CLI() { docker exec -i jenkins java -jar /tmp/jenkins-cli.jar -s http://localhost:8080 -auth "admin:$ADMIN_PASS" "$@"; }

cat > "$WORK/ci/.jenkins-job.xml" <<'XML'
<?xml version="1.1" encoding="UTF-8"?>
<flow-definition plugin="workflow-job">
  <definition class="org.jenkinsci.plugins.workflow.cps.CpsScmFlowDefinition" plugin="workflow-cps">
    <scm class="hudson.plugins.git.GitSCM" plugin="git">
      <userRemoteConfigs><hudson.plugins.git.UserRemoteConfig><url>https://github.com/Anas379110/Enterprise-Resource-Planning-System.git</url></hudson.plugins.git.UserRemoteConfig></userRemoteConfigs>
      <branches><hudson.plugins.git.BranchSpec><name>*/render-microservices</name></hudson.plugins.git.BranchSpec></branches>
    </scm>
    <scriptPath>Jenkinsfile</scriptPath>
    <lightweight>false</lightweight>
  </definition>
</flow-definition>
XML
CLI create-job erp-pipeline < "$WORK/ci/.jenkins-job.xml"

echo "Starting the build..."
CLI build erp-pipeline -s -v || BUILD_RC=$?
echo "===== Jenkins console log (tail) ====="
CLI console erp-pipeline 1 | tail -80 || true
exit ${BUILD_RC:-0}
