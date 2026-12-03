#!/usr/bin/env bash
# Runs this repo's Jenkinsfile on an ephemeral Jenkins controller (Docker container).
# No persistent server: Jenkins starts, runs the pipeline once, and is removed.
set -euo pipefail
ADMIN_PASS="$(head -c 24 /dev/urandom | base64 | tr -dc 'a-zA-Z0-9')"
WORK="$PWD"
mkdir -p ci/.jenkins-init
cat > ci/.jenkins-init/01-admin.groovy <<GROOVY
import jenkins.model.*
import hudson.security.*
def instance = Jenkins.get()
def realm = new HudsonPrivateSecurityRealm(false)
realm.createAccount("admin", System.getenv("ADMIN_PASS"))
instance.setSecurityRealm(realm)
def strategy = new FullControlOnceLoggedInAuthorizationStrategy()
strategy.setAllowAnonymousRead(false)
instance.setAuthorizationStrategy(strategy)
instance.save()
GROOVY

docker run -d --name jenkins \
  -e ADMIN_PASS="$ADMIN_PASS" \
  -e JAVA_OPTS="-Djenkins.install.runSetupWizard=false" \
  -v "$WORK/ci/.jenkins-init:/usr/share/jenkins/ref/init.groovy.d:ro" \
  -v /var/run/docker.sock:/var/run/docker.sock \
  jenkins/jenkins:lts-jdk17 >/dev/null
trap 'docker rm -f jenkins >/dev/null 2>&1 || true' EXIT

echo "Waiting for Jenkins to start..."
for i in $(seq 1 60); do
  if docker logs jenkins 2>&1 | grep -q "Jenkins is fully up and running"; then break; fi
  sleep 5
done
docker logs jenkins 2>&1 | grep -q "Jenkins is fully up and running"

echo "Installing pipeline and git plugins..."
docker exec jenkins jenkins-plugin-cli --plugins git workflow-aggregator >/dev/null
docker restart jenkins >/dev/null
for i in $(seq 1 60); do
  if docker logs jenkins 2>&1 | grep -c "Jenkins is fully up and running" | grep -q 2; then break; fi
  sleep 5
done

echo "Installing build tools inside the container (dotnet SDK, docker CLI, kubeconform)..."
docker exec -u 0 jenkins bash -c '
  apt-get update -qq && apt-get install -y -qq curl docker-cli >/dev/null
  curl -fsSL https://packages.microsoft.com/keys/microsoft.asc | gpg --dearmor -o /usr/share/keyrings/microsoft.gpg
  echo "deb [signed-by=/usr/share/keyrings/microsoft.gpg] https://packages.microsoft.com/debian/12/prod bookworm main" > /etc/apt/sources.list.d/microsoft.list
  apt-get update -qq && apt-get install -y -qq dotnet-sdk-8.0 >/dev/null
  curl -fsSL -o /usr/local/bin/kubeconform https://github.com/yannh/kubeconform/releases/download/v0.6.7/kubeconform-linux-amd64.tar.gz
  tar -xzf /usr/local/bin/kubeconform -C /usr/local/bin 2>/dev/null || true
  mv /usr/local/bin/kubeconform-linux-amd64/kubeconform /usr/local/bin/kubeconform 2>/dev/null || true
  chmod +x /usr/local/bin/kubeconform
'

docker exec jenkins bash -c "curl -fsSL -o /tmp/jenkins-cli.jar http://localhost:8080/jnlpJars/jenkins-cli.jar"
CLI="docker exec jenkins java -jar /tmp/jenkins-cli.jar -s http://localhost:8080 -auth admin:$ADMIN_PASS"

cat > ci/.jenkins-init/job.xml <<'XML'
<?xml version="1.1" encoding="UTF-8"?>
<flow-definition plugin="workflow-job">
  <definition class="org.jenkinsci.plugins.workflow.cps.CpsScmFlowDefinition" plugin="workflow-cps">
    <scm class="hudson.plugins.git.GitSCM" plugin="git">
      <userRemoteConfigs><hudson.plugins.git.UserRemoteConfig><url>https://github.com/Anas379110/Enterprise-Resource-Planning-System.git</url></hudson.plugins.git.UserRemoteConfig></userRemoteConfigs>
      <branches><hudson.plugins.git.BranchSpec><name>*/render-microservices</name></hudson.plugins.git.BranchSpec></branches>
    </scm>
    <scriptPath>Jenkinsfile</scriptPath>
    <lightweight>true</lightweight>
  </definition>
</flow-definition>
XML
docker cp ci/.jenkins-init/job.xml jenkins:/tmp/job.xml
$CLI create-job erp-pipeline < /dev/null 2>/dev/null || true
docker exec jenkins java -jar /tmp/jenkins-cli.jar -s http://localhost:8080 -auth "admin:$ADMIN_PASS" create-job erp-pipeline < ci/.jenkins-init/job.xml 2>/dev/null \
  || docker exec -i jenkins java -jar /tmp/jenkins-cli.jar -s http://localhost:8080 -auth "admin:$ADMIN_PASS" create-job erp-pipeline < ci/.jenkins-init/job.xml

echo "Starting the build..."
docker exec jenkins java -jar /tmp/jenkins-cli.jar -s http://localhost:8080 -auth "admin:$ADMIN_PASS" build erp-pipeline -s -v || true

echo "===== Jenkins console log (tail) ====="
docker exec jenkins java -jar /tmp/jenkins-cli.jar -s http://localhost:8080 -auth "admin:$ADMIN_PASS" console erp-pipeline 1 2>/dev/null | tail -60 || true
