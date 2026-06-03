pipeline {
    agent any

    options {
        timestamps()
        disableConcurrentBuilds()
    }

    environment {
        REGISTRY = 'localhost:5000'
        IMAGE    = 'weather-producer'
    }

    stages {
        stage('Restore') {
            steps {
                sh 'dotnet restore'
            }
        }

        stage('Build') {
            steps {
                sh 'dotnet build -c Release --no-restore'
            }
        }

        stage('Docker Build & Push') {
            steps {
                sh "docker build -t ${REGISTRY}/${IMAGE}:latest ."
                sh "docker push ${REGISTRY}/${IMAGE}:latest"
            }
        }

        stage('Redeploy') {
            steps {
                sh 'docker compose -f /workspace/infra/docker-compose.yml restart producer'
            }
        }
    }

    post {
        success { echo 'producer deployed successfully' }
        failure { echo 'pipeline failed - check logs above' }
    }
}
