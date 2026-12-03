// Mirrors the GitHub Actions pipeline (DECISIONS.md D4). Both run the same stages.
pipeline {
    agent any
    stages {
        stage('Restore') { steps { sh 'dotnet restore api/ErpPlatform.sln' } }
        stage('Build') { steps { sh 'dotnet build api/ErpPlatform.sln -c Release --no-restore' } }
        stage('Test') { steps { sh 'dotnet test api/ErpPlatform.sln -c Release --no-build' } }
        stage('Docker') {
            steps {
                sh 'for s in Gateway Identity Hr Inventory Finance; do docker build -t erp-$(echo $s | tr A-Z a-z) --build-arg SERVICE=Erp.$s api; done'
            }
        }
        stage('Manifests') { steps { sh 'kubeconform -strict -summary k8s/' } }
    }
}
