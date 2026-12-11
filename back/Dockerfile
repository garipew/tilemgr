FROM mcr.microsoft.com/dotnet/sdk:9.0@sha256:f9ddb8a31ae90f4b38d18355d82f03d76dcdd2a57d7235a2ffdf008fab11a862
WORKDIR /app

# Install dependencies
COPY . .
RUN dotnet restore Presentation/Presentation.csproj

# Install dotnet-ef
RUN dotnet tool install --global dotnet-ef --version 9.*
ENV PATH="$PATH:/root/.dotnet/tools"

ENV ASPNETCORE_URLS=http://+:5273
EXPOSE 5273
ENTRYPOINT ["dotnet", "run", "--project", "Presentation", "--no-launch-profile"]
