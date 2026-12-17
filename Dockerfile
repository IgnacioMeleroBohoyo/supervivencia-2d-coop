FROM eclipse-temurin:21-jre
WORKDIR /app
COPY supervivencia-2d-coop.jar /app/supervivencia-2d-coop.jar
EXPOSE 7777
ENTRYPOINT ["java", "-jar", "/app/supervivencia-2d-coop.jar", "servidor", "7777"]
