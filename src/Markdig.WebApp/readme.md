# Deploying the Markdig WebApp

Push a new stable version tag (for example, `1.9.0`) to `xoofx/markdig`.
After the [CI build](../../.github/workflows/ci.yml) tests and publishes the release,
`deploy-webapp` publishes the tagged .NET 10 app to the production slot of
`markdig` in `new_resource_group`. Branches, pull requests and prerelease tags do not deploy.
Editing a GitHub release does not trigger a second deployment.

## One-time setup

1. In **Settings → Environments**, create `markdig-webapp`. Under **Deployment branches and tags**,
   select **Selected branches and tags** and add only a **Tag** rule for `*.*.*`.
   Restrict creation and updates of release tags to trusted maintainers using a repository ruleset.
   The Azure identity trusts this environment, so configure these protections before granting it access.
2. Sign in with `az login` and select the subscription containing `markdig`.
   Run this in PowerShell 7.3+ with permission to create managed identities and assign roles.
   It creates a dedicated identity with **Website Contributor** scoped to this app only.

```powershell
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$group = 'new_resource_group'
$name = 'markdig-github-deploy'
$app = az webapp show -g $group -n markdig --query '{id:id,location:location}' -o json | ConvertFrom-Json
$identity = az identity create -g $group -n $name --location $app.location -o json | ConvertFrom-Json
az identity federated-credential create -g $group --identity-name $name --name github-markdig-webapp `
    --issuer https://token.actions.githubusercontent.com `
    --subject 'repo:xoofx/markdig:environment:markdig-webapp' `
    --audiences api://AzureADTokenExchange -o none
az role assignment create --role 'Website Contributor' --scope $app.id `
    --assignee-object-id $identity.principalId --assignee-principal-type ServicePrincipal -o none

"AZURE_CLIENT_ID=$($identity.clientId)"
"AZURE_TENANT_ID=$($identity.tenantId)"
"AZURE_SUBSCRIPTION_ID=$(az account show --query id -o tsv)"
```

3. Add the three printed values as **Environment secrets** in `markdig-webapp`.
   GitHub Actions uses OpenID Connect; no client secret or publish profile is needed.

## Verification and retry

The deployment checks [API health](https://markdig.azurewebsites.net/api/health)
for status `ok` and the tagged Markdig file version (for example, `1.9.0.0`).
If deployment fails, fix the cause and use **Re-run failed jobs** on the tag's CI run.
Only the latest published release can deploy, so retrying an older run cannot roll back the app.
