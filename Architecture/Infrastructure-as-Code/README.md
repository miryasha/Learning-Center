# Infrastructure as Code: a Roadmap from Scratch, with Blueprints

One picture-first page: how to go from empty servers to a running system built entirely from files in Git, on your own
machines, with no cloud provider. The page has three parts:

- **The roadmap:** layer by layer, from the hypervisor (by hand, once) to VMs (OpenTofu), their insides (Ansible), the
  platform and services (Argo CD), and the clients. It also covers how a change travels and when each stage is really done.
- **Blueprint diagrams:** the layers, the change flow, one repository for every environment, and the shared base under
  two kinds of work.
- **Pros and cons of two kinds of work** on the same base: desktop apps controlled from your servers, and a web app built
  on the same portal idea. Three decisions, each between two options.

Any programming language: the page is about servers, not code. The details of each layer come later.

## Open it

Double-click `index.html`. It opens in Edge or Chrome and works from your disk. (GitHub shows its source code
instead of the page.)

## Change it

Edit `_source/page.html` (the sections) or `_source/doc.json` (the title and the facts under it), then:

```sh
node _source/build.mjs
node ../Microservices/tools/check-pages.mjs . --shots <a folder for the pictures>
```

The first builds `index.html`. The second opens it in a real browser, plays every diagram and checks that every
label fits its box. The diagram rules (colors, sizes, text fit) are the same as in
`../Microservices/_source/AUTHORING.md`, "Diagrams".
