// Reference pipeline (see DECISIONS.md D4): GitHub Actions is the live CI.
// This file mirrors the same stages for a self-hosted Jenkins setup.
pipeline {
    agent any
    stages {
        stage('Restore') { steps { sh 'dotnet restore api/ErpPlatform.sln' } }
        stage('Build') { steps { sh 'dotnet build api/ErpPlatform.sln -c Release --no-restore' } }
        stage('Test') { steps { sh 'dotnet test api/ErpPlatform.sln -c Release --no-build' } }
        stage('Docker') { steps { sh 'docker build -t erp-api api' } }
    }
}
